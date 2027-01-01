export type PackStatus =
  | 'NotInstalled'
  | 'CheckingVersion'
  | 'CheckingStorage'
  | 'Downloading'
  | 'VerifyingChecksum'
  | 'VerifyingIntegrity'
  | 'Installing'
  | 'Installed'
  | 'Failed'
  | 'Incompatible';

export interface SimStepLog {
  step: number;
  status: PackStatus;
  detail: string;
  ok: boolean;
}

export interface SimPackRequest {
  packId: string;
  version: string;
  minAppVersion: string;
  currentAppVersion: string;
  sizeBytes: number;
  availableStorageBytes: number;
  previouslyInstalledVersion: string | null;
  injectFault: 'none' | 'network_drop' | 'checksum_mismatch' | 'size_mismatch' | 'version_mismatch';
  retriesAllowed?: number;
}

export interface SimPackOutcome {
  success: boolean;
  finalStatus: PackStatus;
  activeVersionAfter: string | null;
  stagingCleaned: boolean;
  manifestUpdated: boolean;
  requiredStorageBytes: number;
  logs: SimStepLog[];
}

export const SAFETY_MARGIN_BYTES = 150 * 1024 * 1024;
export const STORAGE_MULTIPLIER = 1.25;

export function computeRequiredStorageBytes(packSizeBytes: number): number {
  return Math.ceil(packSizeBytes * STORAGE_MULTIPLIER) + SAFETY_MARGIN_BYTES;
}

export function compareSemver(a: string, b: string): number {
  const pa = a.split('.').map((n) => parseInt(n, 10) || 0);
  const pb = b.split('.').map((n) => parseInt(n, 10) || 0);
  for (let i = 0; i < 3; i++) {
    if ((pa[i] ?? 0) !== (pb[i] ?? 0)) return (pa[i] ?? 0) - (pb[i] ?? 0);
  }
  return 0;
}

export function simulateAtomicInstall(req: SimPackRequest): SimPackOutcome {
  const logs: SimStepLog[] = [];
  const requiredStorageBytes = computeRequiredStorageBytes(req.sizeBytes);
  const preservePrev = req.previouslyInstalledVersion;

  // 1. Version compatibility check
  if (req.injectFault === 'version_mismatch' || compareSemver(req.currentAppVersion, req.minAppVersion) < 0) {
    logs.push({
      step: 1,
      status: 'Incompatible',
      detail: `App ${req.currentAppVersion} is older than required ${req.minAppVersion}. Previous version preserved.`,
      ok: false,
    });
    return {
      success: false,
      finalStatus: 'Incompatible',
      activeVersionAfter: preservePrev,
      stagingCleaned: true,
      manifestUpdated: false,
      requiredStorageBytes,
      logs,
    };
  }
  logs.push({
    step: 1,
    status: 'CheckingVersion',
    detail: `App ${req.currentAppVersion} satisfies minAppVersion ${req.minAppVersion}.`,
    ok: true,
  });

  // 2. Storage check
  if (req.availableStorageBytes < requiredStorageBytes) {
    logs.push({
      step: 2,
      status: 'Failed',
      detail: `Insufficient storage: need ${(requiredStorageBytes / (1024 * 1024)).toFixed(0)} MB free, got ${(req.availableStorageBytes / (1024 * 1024)).toFixed(0)} MB.`,
      ok: false,
    });
    return {
      success: false,
      finalStatus: 'Failed',
      activeVersionAfter: preservePrev,
      stagingCleaned: true,
      manifestUpdated: false,
      requiredStorageBytes,
      logs,
    };
  }
  logs.push({
    step: 2,
    status: 'CheckingStorage',
    detail: `Storage check passed (${(req.availableStorageBytes / (1024 * 1024)).toFixed(0)} MB free >= ${(requiredStorageBytes / (1024 * 1024)).toFixed(0)} MB required).`,
    ok: true,
  });

  // 3. Staging download with retry simulation
  if (req.injectFault === 'network_drop') {
    const retries = req.retriesAllowed ?? 3;
    logs.push({
      step: 3,
      status: 'Failed',
      detail: `Download interrupted after ${retries} exponential-backoff retries. Partial .tmp retained for resume; installed pack untouched.`,
      ok: false,
    });
    return {
      success: false,
      finalStatus: 'Failed',
      activeVersionAfter: preservePrev,
      stagingCleaned: false,
      manifestUpdated: false,
      requiredStorageBytes,
      logs,
    };
  }
  logs.push({
    step: 3,
    status: 'Downloading',
    detail: `Downloaded ${(req.sizeBytes / (1024 * 1024)).toFixed(0)} MB to .staging/${req.packId}_${req.version}.tmp.`,
    ok: true,
  });

  // 4. Streaming SHA-256 verification
  if (req.injectFault === 'checksum_mismatch') {
    logs.push({
      step: 4,
      status: 'Failed',
      detail: `SHA-256 digest mismatch! Staging .tmp purged immediately. Previous version (${preservePrev ?? 'none'}) preserved.`,
      ok: false,
    });
    return {
      success: false,
      finalStatus: 'Failed',
      activeVersionAfter: preservePrev,
      stagingCleaned: true,
      manifestUpdated: false,
      requiredStorageBytes,
      logs,
    };
  }
  logs.push({
    step: 4,
    status: 'VerifyingChecksum',
    detail: `Streaming SHA-256 digest matches manifest.`,
    ok: true,
  });

  // 5. Integrity check
  if (req.injectFault === 'size_mismatch') {
    logs.push({
      step: 5,
      status: 'Failed',
      detail: `Bundle byte length mismatch against manifest. Staging .tmp purged; previous version preserved.`,
      ok: false,
    });
    return {
      success: false,
      finalStatus: 'Failed',
      activeVersionAfter: preservePrev,
      stagingCleaned: true,
      manifestUpdated: false,
      requiredStorageBytes,
      logs,
    };
  }
  logs.push({
    step: 5,
    status: 'VerifyingIntegrity',
    detail: `Exact byte length and dependency prerequisites verified.`,
    ok: true,
  });

  // 6. Atomic install
  logs.push({
    step: 6,
    status: 'Installing',
    detail: `Moved .tmp into .installed/${req.packId}/${req.version}/ (keeping previous backup until commit).`,
    ok: true,
  });

  // 7. Commit local manifest atomically
  logs.push({
    step: 7,
    status: 'Installing',
    detail: `Committed local-manifest.json via write-tmp -> backup -> atomic rename.`,
    ok: true,
  });

  // 8. Finalize & clean previous
  logs.push({
    step: 8,
    status: 'Installed',
    detail: preservePrev
      ? `Pack marked Installed (v${req.version}). Removed superseded v${preservePrev} directory.`
      : `Pack marked Installed (v${req.version}). Staging cleaned.`,
    ok: true,
  });

  return {
    success: true,
    finalStatus: 'Installed',
    activeVersionAfter: req.version,
    stagingCleaned: true,
    manifestUpdated: true,
    requiredStorageBytes,
    logs,
  };
}
