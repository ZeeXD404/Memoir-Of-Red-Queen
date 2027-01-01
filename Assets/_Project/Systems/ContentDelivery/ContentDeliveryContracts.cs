// Memoir of Red Queen — Content Delivery Contracts
// Defines data models for Hybrid Local APK + Remote Addressables content packs.

using System;
using System.Collections.Generic;

namespace MemoirOfRedQueen.ContentDelivery
{
    public enum ContentPackPlacement
    {
        Local,
        Remote
    }

    public enum ContentPackStatus
    {
        NotInstalled,
        CheckingVersion,
        CheckingStorage,
        Downloading,
        VerifyingChecksum,
        VerifyingIntegrity,
        Installing,
        Installed,
        Paused,
        Failed,
        Incompatible
    }

    [Serializable]
    public sealed class ContentPackDescriptor
    {
        public string packId = string.Empty;
        public string displayName = string.Empty;
        public string version = "0.1.0";
        public string minAppVersion = "0.1.0";
        public ContentPackPlacement placement = ContentPackPlacement.Remote;
        public bool requiredAtStartup;
        public long sizeBytes;
        public string sha256 = string.Empty;
        public string relativeUrl = string.Empty;
        public List<string> dependencies = new List<string>();
    }

    [Serializable]
    public sealed class ContentManifest
    {
        public int manifestSchemaVersion = 1;
        public string appVersion = "0.1.0";
        public string generatedAtUtc = string.Empty;
        public string remoteBaseUrl = string.Empty;
        public List<ContentPackDescriptor> packs = new List<ContentPackDescriptor>();
    }

    [Serializable]
    public sealed class InstalledPackRecord
    {
        public string packId = string.Empty;
        public string version = string.Empty;
        public long sizeBytes;
        public string sha256 = string.Empty;
        public string installedPath = string.Empty;
        public string installedAtUtc = string.Empty;
    }

    [Serializable]
    public sealed class LocalContentManifest
    {
        public int schemaVersion = 1;
        public string lastUpdatedUtc = string.Empty;
        public List<InstalledPackRecord> installedPacks = new List<InstalledPackRecord>();
    }

    public sealed class ContentInstallResult
    {
        public bool Success { get; }
        public ContentPackStatus FinalStatus { get; }
        public string Message { get; }

        public ContentInstallResult(bool success, ContentPackStatus finalStatus, string message)
        {
            Success = success;
            FinalStatus = finalStatus;
            Message = message;
        }
    }
}
