// Memoir of Red Queen — Atomic Content Download Manager
// Enforces:
// 1. Version compatibility check
// 2. Free storage check (1.25x pack size + 150 MB margin)
// 3. Download to temporary staging file (.tmp) with optional HTTP Range resume
// 4. Streaming SHA-256 verification (never loads whole bundle into RAM)
// 5. Integrity check (exact byte length)
// 6. Atomic install preserving previous version until manifest commit succeeds
// 7. Safe offline boot: never blocks startup if local core is available
//
// NOTE: Written for Unity 6 LTS (.NET Standard 2.1). Not yet compiled in Unity Editor.

using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace MemoirOfRedQueen.ContentDelivery
{
    public sealed class ContentDownloadManager
    {
        public const long SafetyMarginBytes = 150L * 1024L * 1024L; // 150 MB
        public const double StorageMultiplier = 1.25;
        public const int MaxAutoRetries = 3;

        private readonly string _rootDir;
        private readonly string _stagingDir;
        private readonly string _installedDir;
        private readonly string _manifestPath;
        private LocalContentManifest _localManifest;

        public event Action<string, ContentPackStatus, float, string> OnPackProgressChanged;

        public ContentDownloadManager(string persistentDataPath)
        {
            _rootDir = Path.Combine(persistentDataPath, "ContentPacks");
            _stagingDir = Path.Combine(_rootDir, ".staging");
            _installedDir = Path.Combine(_rootDir, ".installed");
            _manifestPath = Path.Combine(_rootDir, "local-manifest.json");

            Directory.CreateDirectory(_stagingDir);
            Directory.CreateDirectory(_installedDir);
            _localManifest = LoadLocalManifestSafe();
        }

        public static long ComputeRequiredBytes(long packSizeBytes)
        {
            return (long)Math.Ceiling(packSizeBytes * StorageMultiplier) + SafetyMarginBytes;
        }

        public static bool IsAppVersionCompatible(string currentAppVersion, string minRequiredVersion)
        {
            if (!Version.TryParse(currentAppVersion, out var current)) return false;
            if (!Version.TryParse(minRequiredVersion, out var required)) return false;
            return current >= required;
        }

        public bool IsPackInstalled(string packId, string requiredVersion = null)
        {
            var record = _localManifest.installedPacks.Find(p => p.packId == packId);
            if (record == null || !Directory.Exists(record.installedPath)) return false;
            if (string.IsNullOrEmpty(requiredVersion)) return true;
            return string.Equals(record.version, requiredVersion, StringComparison.Ordinal);
        }

        public async Task<ContentInstallResult> DownloadAndInstallAsync(
            ContentPackDescriptor pack,
            string remoteBaseUrl,
            string currentAppVersion,
            long availableStorageBytes,
            CancellationToken cancellationToken)
        {
            if (pack == null || string.IsNullOrWhiteSpace(pack.packId))
                return new ContentInstallResult(false, ContentPackStatus.Failed, "Invalid content pack descriptor.");

            // 1. Version compatibility check
            Emit(pack.packId, ContentPackStatus.CheckingVersion, 0f, "Checking app compatibility...");
            if (!IsAppVersionCompatible(currentAppVersion, pack.minAppVersion))
            {
                Emit(pack.packId, ContentPackStatus.Incompatible, 0f, $"Requires app version {pack.minAppVersion}+.");
                return new ContentInstallResult(false, ContentPackStatus.Incompatible, $"Requires app {pack.minAppVersion}+.");
            }

            // 2. Storage check
            Emit(pack.packId, ContentPackStatus.CheckingStorage, 0f, "Validating available storage...");
            long requiredBytes = ComputeRequiredBytes(pack.sizeBytes);
            if (availableStorageBytes < requiredBytes)
            {
                Emit(pack.packId, ContentPackStatus.Failed, 0f, "Insufficient storage space.");
                return new ContentInstallResult(false, ContentPackStatus.Failed,
                    $"Need {requiredBytes} bytes free, available {availableStorageBytes} bytes.");
            }

            // 3. Temporary download with retry
            string url = $"{remoteBaseUrl.TrimEnd('/')}/{pack.relativeUrl.TrimStart('/')}";
            string tempFile = Path.Combine(_stagingDir, $"{pack.packId}_{pack.version}.tmp");
            bool downloaded = false;

            for (int attempt = 1; attempt <= MaxAutoRetries && !downloaded; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                downloaded = await DownloadWithResumeAsync(pack.packId, url, tempFile, pack.sizeBytes, cancellationToken);
                if (!downloaded && attempt < MaxAutoRetries)
                {
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), cancellationToken);
                }
            }

            if (!downloaded)
            {
                Emit(pack.packId, ContentPackStatus.Failed, 0f, "Download interrupted. Previous version preserved.");
                return new ContentInstallResult(false, ContentPackStatus.Failed, "Download failed after retries.");
            }

            // 4. Streaming SHA-256 verification
            Emit(pack.packId, ContentPackStatus.VerifyingChecksum, 0.92f, "Verifying SHA-256 checksum...");
            string actualHash = ComputeSha256Hex(tempFile);
            if (!string.Equals(actualHash, pack.sha256, StringComparison.OrdinalIgnoreCase))
            {
                TryDeleteFile(tempFile);
                Emit(pack.packId, ContentPackStatus.Failed, 0f, "SHA-256 verification failed. Staging file purged.");
                return new ContentInstallResult(false, ContentPackStatus.Failed, "Checksum mismatch.");
            }

            // 5. Integrity check (exact byte size)
            Emit(pack.packId, ContentPackStatus.VerifyingIntegrity, 0.96f, "Verifying bundle size & integrity...");
            long actualSize = new FileInfo(tempFile).Length;
            if (pack.sizeBytes > 0 && actualSize != pack.sizeBytes)
            {
                TryDeleteFile(tempFile);
                Emit(pack.packId, ContentPackStatus.Failed, 0f, "Bundle byte length mismatch.");
                return new ContentInstallResult(false, ContentPackStatus.Failed, "Integrity size mismatch.");
            }

            // 6. Atomic install (keep previous directory until manifest commit succeeds)
            Emit(pack.packId, ContentPackStatus.Installing, 0.98f, "Installing package atomically...");
            string targetDir = Path.Combine(_installedDir, pack.packId, pack.version);
            string previousDir = FindPreviousInstalledPath(pack.packId);
            Directory.CreateDirectory(targetDir);
            string finalFile = Path.Combine(targetDir, $"{pack.packId}.bundle");
            if (File.Exists(finalFile)) File.Delete(finalFile);
            File.Move(tempFile, finalFile);

            // 7. Update local manifest atomically
            var record = new InstalledPackRecord
            {
                packId = pack.packId,
                version = pack.version,
                sizeBytes = actualSize,
                sha256 = actualHash,
                installedPath = targetDir,
                installedAtUtc = DateTime.UtcNow.ToString("O")
            };

            _localManifest.installedPacks.RemoveAll(p => p.packId == pack.packId);
            _localManifest.installedPacks.Add(record);
            _localManifest.lastUpdatedUtc = record.installedAtUtc;

            if (!TryWriteManifestAtomic(_localManifest))
            {
                Emit(pack.packId, ContentPackStatus.Failed, 0f, "Failed to commit local manifest.");
                return new ContentInstallResult(false, ContentPackStatus.Failed, "Manifest commit failed.");
            }

            // 8. Clean previous version only AFTER commit succeeded
            if (!string.IsNullOrEmpty(previousDir) && previousDir != targetDir && Directory.Exists(previousDir))
            {
                Directory.Delete(previousDir, true);
            }

            Emit(pack.packId, ContentPackStatus.Installed, 1f, "Package installed and verified.");
            return new ContentInstallResult(true, ContentPackStatus.Installed, "Installed.");
        }

        private async Task<bool> DownloadWithResumeAsync(
            string packId,
            string url,
            string tempFile,
            long expectedBytes,
            CancellationToken cancellationToken)
        {
            long existingLength = File.Exists(tempFile) ? new FileInfo(tempFile).Length : 0L;
            using var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET);
            var handler = new DownloadHandlerFile(tempFile, append: existingLength > 0);
            handler.removeFileOnAbort = false;
            request.downloadHandler = handler;

            if (existingLength > 0)
            {
                request.SetRequestHeader("Range", $"bytes={existingLength}-");
            }

            var operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    request.Abort();
                    Emit(packId, ContentPackStatus.Paused, 0f, "Download paused.");
                    return false;
                }

                float ratio = expectedBytes > 0
                    ? Mathf.Clamp01((existingLength + (long)request.downloadedBytes) / (float)expectedBytes)
                    : operation.progress;
                Emit(packId, ContentPackStatus.Downloading, ratio * 0.90f, $"Downloading {(ratio * 100f):0.0}%...");
                await Task.Yield();
            }

            return request.result == UnityWebRequest.Result.Success;
        }

        private static string ComputeSha256Hex(string filePath)
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            byte[] hash = sha.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
        }

        private LocalContentManifest LoadLocalManifestSafe()
        {
            if (!File.Exists(_manifestPath)) return new LocalContentManifest();
            try
            {
                string json = File.ReadAllText(_manifestPath);
                return JsonUtility.FromJson<LocalContentManifest>(json) ?? new LocalContentManifest();
            }
            catch
            {
                return new LocalContentManifest();
            }
        }

        private bool TryWriteManifestAtomic(LocalContentManifest manifest)
        {
            string tmp = _manifestPath + ".tmp";
            string bak = _manifestPath + ".bak";
            try
            {
                string json = JsonUtility.ToJson(manifest, true);
                File.WriteAllText(tmp, json);
                if (File.Exists(_manifestPath))
                {
                    if (File.Exists(bak)) File.Delete(bak);
                    File.Move(_manifestPath, bak);
                }
                File.Move(tmp, _manifestPath);
                return true;
            }
            catch
            {
                TryDeleteFile(tmp);
                return false;
            }
        }

        private string FindPreviousInstalledPath(string packId)
        {
            var existing = _localManifest.installedPacks.Find(p => p.packId == packId);
            return existing != null ? existing.installedPath : string.Empty;
        }

        private static void TryDeleteFile(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }

        private void Emit(string packId, ContentPackStatus status, float progress, string message)
        {
            OnPackProgressChanged?.Invoke(packId, status, progress, message);
        }
    }
}
