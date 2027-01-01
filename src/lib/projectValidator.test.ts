import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { validateAddressablesConfig, detectCircularDependencies, type AddressablesConfig } from './addressablesValidator';
import { simulateAtomicInstall, computeRequiredStorageBytes } from './contentManagerSim';

const ROOT = process.cwd();

test('all 13 required Phase 0 and Packaging markdown documents exist and are non-empty', () => {
  const requiredDocs = [
    'Documentation/PROJECT_ARCHITECTURE.md',
    'Documentation/TECHNICAL_SPECIFICATION.md',
    'Documentation/ASSET_PIPELINE.md',
    'Documentation/ASSET_REGISTRY.md',
    'Documentation/DEVELOPMENT_ROADMAP.md',
    'Documentation/PHASE_0_REPORT.md',
    'Documentation/ANDROID_PACKAGING.md',
    'Documentation/CONTENT_DELIVERY_ARCHITECTURE.md',
    'Documentation/ADDRESSABLES_CONFIGURATION.md',
    'Documentation/BUILD_PIPELINE.md',
    'Documentation/GITHUB_RELEASE_GUIDE.md',
    'Documentation/ANDROID_OPTIMIZATION_REPORT.md',
    'Documentation/RELEASE_VALIDATION_REPORT.md',
  ];

  for (const relPath of requiredDocs) {
    const full = path.join(ROOT, relPath);
    assert.ok(fs.existsSync(full), `Missing doc: ${relPath}`);
    assert.ok(fs.readFileSync(full, 'utf8').trim().length > 200, `Doc too short: ${relPath}`);
  }
});

test('all 3 GitHub Actions workflows and 3 Editor build scripts exist with zero hardcoded secrets', () => {
  const files = [
    '.github/workflows/android-build.yml',
    '.github/workflows/windows-build.yml',
    '.github/workflows/content-build.yml',
    'BuildScripts/Editor/BuildAndroid.cs',
    'BuildScripts/Editor/BuildWindows.cs',
    'BuildScripts/Editor/BuildValidation.cs',
  ];

  for (const relPath of files) {
    const full = path.join(ROOT, relPath);
    assert.ok(fs.existsSync(full), `Missing file: ${relPath}`);
    const content = fs.readFileSync(full, 'utf8');
    assert.doesNotMatch(content, /ghp_[A-Za-z0-9]{20,}/, `Suspicious token in ${relPath}`);
    assert.doesNotMatch(content, /BEGIN (RSA|PRIVATE) KEY/, `Private key in ${relPath}`);
  }

  const androidWorkflow = fs.readFileSync(path.join(ROOT, '.github/workflows/android-build.yml'), 'utf8');
  assert.match(androidWorkflow, /COUNT.*-ne 1/, 'Android workflow must strictly verify exactly 1 APK');
  assert.match(androidWorkflow, /sha256sum/, 'Android workflow must compute SHA-256');
  assert.match(androidWorkflow, /androidAppBundle:\s*false/, 'Android workflow must emit APK, not AAB');
});

test('Addressables config JSON passes validation and stays inside 200-300 MB APK band', () => {
  const raw = fs.readFileSync(path.join(ROOT, 'ContentDelivery/ReleaseConfig/addressables-groups.json'), 'utf8');
  const config = JSON.parse(raw) as AddressablesConfig;
  const report = validateAddressablesConfig(config);

  assert.equal(report.isValid, true);
  assert.equal(report.withinTargetBand, true);
  assert.deepEqual(report.circularDependencies, []);
  assert.deepEqual(report.missingDependencies, []);
  assert.deepEqual(report.startupRemoteViolations, []);
});

test('Addressables validator catches circular dependencies and startup remote violations', () => {
  const badConfig: AddressablesConfig = {
    schemaVersion: 1,
    buildRemoteCatalog: true,
    bundleNamingMode: 'AppendHashToAssetBundleName',
    estimatedUnityRuntimeOverheadMb: 68,
    targetCoreApkBandMb: { min: 200, max: 300 },
    groups: [
      {
        name: 'a',
        placement: 'Remote',
        packStrategy: 'PackTogether',
        compression: 'LZ4',
        requiredAtStartup: true,
        estimatedSizeMb: 20,
        contents: [],
        dependencies: ['b'],
      },
      {
        name: 'b',
        placement: 'Local',
        packStrategy: 'PackTogether',
        compression: 'LZ4',
        requiredAtStartup: false,
        estimatedSizeMb: 20,
        contents: [],
        dependencies: ['a'],
      },
    ],
  };

  const cycles = detectCircularDependencies(badConfig.groups);
  assert.ok(cycles.length > 0, 'Should detect circular dependency a -> b -> a');
  const report = validateAddressablesConfig(badConfig);
  assert.equal(report.isValid, false);
  assert.deepEqual(report.startupRemoteViolations, ['a']);
});

test('Atomic Content Manager never marks failed checksum or network drop as Installed', () => {
  const size = 200 * 1024 * 1024;
  const enoughStorage = computeRequiredStorageBytes(size) + 1024;

  const checksumFail = simulateAtomicInstall({
    packId: 'env_laboratory_core',
    version: '0.2.0',
    minAppVersion: '0.1.0',
    currentAppVersion: '0.1.0',
    sizeBytes: size,
    availableStorageBytes: enoughStorage,
    previouslyInstalledVersion: '0.1.0',
    injectFault: 'checksum_mismatch',
  });
  assert.equal(checksumFail.success, false);
  assert.equal(checksumFail.finalStatus, 'Failed');
  assert.equal(checksumFail.activeVersionAfter, '0.1.0');
  assert.equal(checksumFail.stagingCleaned, true);
  assert.equal(checksumFail.manifestUpdated, false);

  const networkFail = simulateAtomicInstall({
    packId: 'env_laboratory_core',
    version: '0.2.0',
    minAppVersion: '0.1.0',
    currentAppVersion: '0.1.0',
    sizeBytes: size,
    availableStorageBytes: enoughStorage,
    previouslyInstalledVersion: '0.1.0',
    injectFault: 'network_drop',
  });
  assert.equal(networkFail.success, false);
  assert.equal(networkFail.activeVersionAfter, '0.1.0');
  assert.equal(networkFail.stagingCleaned, false);
  assert.equal(networkFail.manifestUpdated, false);

  const lowStorage = simulateAtomicInstall({
    packId: 'env_laboratory_core',
    version: '0.2.0',
    minAppVersion: '0.1.0',
    currentAppVersion: '0.1.0',
    sizeBytes: size,
    availableStorageBytes: 50 * 1024 * 1024,
    previouslyInstalledVersion: '0.1.0',
    injectFault: 'none',
  });
  assert.equal(lowStorage.success, false);
  assert.equal(lowStorage.finalStatus, 'Failed');
  assert.equal(lowStorage.manifestUpdated, false);

  const success = simulateAtomicInstall({
    packId: 'env_laboratory_core',
    version: '0.2.0',
    minAppVersion: '0.1.0',
    currentAppVersion: '0.1.0',
    sizeBytes: size,
    availableStorageBytes: enoughStorage,
    previouslyInstalledVersion: '0.1.0',
    injectFault: 'none',
  });
  assert.equal(success.success, true);
  assert.equal(success.finalStatus, 'Installed');
  assert.equal(success.activeVersionAfter, '0.2.0');
  assert.equal(success.manifestUpdated, true);
});
