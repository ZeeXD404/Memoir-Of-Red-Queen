import docArch from '../../Documentation/PROJECT_ARCHITECTURE.md?raw';
import docTech from '../../Documentation/TECHNICAL_SPECIFICATION.md?raw';
import docAssetPipe from '../../Documentation/ASSET_PIPELINE.md?raw';
import docAssetReg from '../../Documentation/ASSET_REGISTRY.md?raw';
import docRoadmap from '../../Documentation/DEVELOPMENT_ROADMAP.md?raw';
import docPhase0 from '../../Documentation/PHASE_0_REPORT.md?raw';
import docAndroidPkg from '../../Documentation/ANDROID_PACKAGING.md?raw';
import docContentArch from '../../Documentation/CONTENT_DELIVERY_ARCHITECTURE.md?raw';
import docAddrCfg from '../../Documentation/ADDRESSABLES_CONFIGURATION.md?raw';
import docBuildPipe from '../../Documentation/BUILD_PIPELINE.md?raw';
import docGhRelease from '../../Documentation/GITHUB_RELEASE_GUIDE.md?raw';
import docAndroidOpt from '../../Documentation/ANDROID_OPTIMIZATION_REPORT.md?raw';
import docRelVal from '../../Documentation/RELEASE_VALIDATION_REPORT.md?raw';

import ymlAndroid from '../../.github/workflows/android-build.yml?raw';
import ymlWindows from '../../.github/workflows/windows-build.yml?raw';
import ymlContent from '../../.github/workflows/content-build.yml?raw';

import csContracts from '../../Assets/_Project/Systems/Core/IMoirContracts.cs?raw';
import csCdContracts from '../../Assets/_Project/Systems/ContentDelivery/ContentDeliveryContracts.cs?raw';
import csCdManager from '../../Assets/_Project/Systems/ContentDelivery/ContentDownloadManager.cs?raw';
import csBuildVal from '../../BuildScripts/Editor/BuildValidation.cs?raw';
import csBuildAndroid from '../../BuildScripts/Editor/BuildAndroid.cs?raw';
import csBuildWindows from '../../BuildScripts/Editor/BuildWindows.cs?raw';

import jsonAddr from '../../ContentDelivery/ReleaseConfig/addressables-groups.json';
import jsonRelease from '../../ContentDelivery/ReleaseConfig/release-config.json';
import jsonUrp from '../../ContentDelivery/ReleaseConfig/urp-platform-profiles.json';
import jsonManifestRaw from '../../ContentDelivery/Manifests/content-manifest.template.json?raw';
import jsonAddrRaw from '../../ContentDelivery/ReleaseConfig/addressables-groups.json?raw';
import jsonReleaseRaw from '../../ContentDelivery/ReleaseConfig/release-config.json?raw';
import jsonUrpRaw from '../../ContentDelivery/ReleaseConfig/urp-platform-profiles.json?raw';

import type { AddressablesConfig } from '../lib/addressablesValidator';

export interface ProjectArtifact {
  id: string;
  title: string;
  path: string;
  group: 'Phase 0 Docs' | 'Packaging & CI Docs' | 'GitHub Workflows' | 'C# Scripts' | 'JSON Configs';
  language: 'markdown' | 'yaml' | 'csharp' | 'json';
  content: string;
}

export const INITIAL_ADDRESSABLES_CONFIG = jsonAddr as AddressablesConfig;
export const RELEASE_CONFIG = jsonRelease;
export const URP_PROFILES = jsonUrp.profiles;

export const PROJECT_ARTIFACTS: ProjectArtifact[] = [
  { id: 'doc-phase0', title: 'Phase 0 Audit Report', path: 'Documentation/PHASE_0_REPORT.md', group: 'Phase 0 Docs', language: 'markdown', content: docPhase0 },
  { id: 'doc-arch', title: 'Project Architecture', path: 'Documentation/PROJECT_ARCHITECTURE.md', group: 'Phase 0 Docs', language: 'markdown', content: docArch },
  { id: 'doc-tech', title: 'Technical Specification', path: 'Documentation/TECHNICAL_SPECIFICATION.md', group: 'Phase 0 Docs', language: 'markdown', content: docTech },
  { id: 'doc-pipe', title: 'Asset Pipeline', path: 'Documentation/ASSET_PIPELINE.md', group: 'Phase 0 Docs', language: 'markdown', content: docAssetPipe },
  { id: 'doc-reg', title: 'Asset Registry', path: 'Documentation/ASSET_REGISTRY.md', group: 'Phase 0 Docs', language: 'markdown', content: docAssetReg },
  { id: 'doc-road', title: 'Development Roadmap', path: 'Documentation/DEVELOPMENT_ROADMAP.md', group: 'Phase 0 Docs', language: 'markdown', content: docRoadmap },

  { id: 'doc-pkg', title: 'Android Packaging', path: 'Documentation/ANDROID_PACKAGING.md', group: 'Packaging & CI Docs', language: 'markdown', content: docAndroidPkg },
  { id: 'doc-cda', title: 'Content Delivery Architecture', path: 'Documentation/CONTENT_DELIVERY_ARCHITECTURE.md', group: 'Packaging & CI Docs', language: 'markdown', content: docContentArch },
  { id: 'doc-addr', title: 'Addressables Configuration', path: 'Documentation/ADDRESSABLES_CONFIGURATION.md', group: 'Packaging & CI Docs', language: 'markdown', content: docAddrCfg },
  { id: 'doc-bp', title: 'Build Pipeline', path: 'Documentation/BUILD_PIPELINE.md', group: 'Packaging & CI Docs', language: 'markdown', content: docBuildPipe },
  { id: 'doc-gh', title: 'GitHub Release Guide', path: 'Documentation/GITHUB_RELEASE_GUIDE.md', group: 'Packaging & CI Docs', language: 'markdown', content: docGhRelease },
  { id: 'doc-opt', title: 'Android Optimization Report', path: 'Documentation/ANDROID_OPTIMIZATION_REPORT.md', group: 'Packaging & CI Docs', language: 'markdown', content: docAndroidOpt },
  { id: 'doc-val', title: 'Release Validation Report', path: 'Documentation/RELEASE_VALIDATION_REPORT.md', group: 'Packaging & CI Docs', language: 'markdown', content: docRelVal },

  { id: 'yml-android', title: 'Android APK Workflow', path: '.github/workflows/android-build.yml', group: 'GitHub Workflows', language: 'yaml', content: ymlAndroid },
  { id: 'yml-windows', title: 'Windows x64 Workflow', path: '.github/workflows/windows-build.yml', group: 'GitHub Workflows', language: 'yaml', content: ymlWindows },
  { id: 'yml-content', title: 'Addressables Content Workflow', path: '.github/workflows/content-build.yml', group: 'GitHub Workflows', language: 'yaml', content: ymlContent },

  { id: 'cs-core', title: 'IMoirContracts.cs', path: 'Assets/_Project/Systems/Core/IMoirContracts.cs', group: 'C# Scripts', language: 'csharp', content: csContracts },
  { id: 'cs-cdc', title: 'ContentDeliveryContracts.cs', path: 'Assets/_Project/Systems/ContentDelivery/ContentDeliveryContracts.cs', group: 'C# Scripts', language: 'csharp', content: csCdContracts },
  { id: 'cs-cdm', title: 'ContentDownloadManager.cs', path: 'Assets/_Project/Systems/ContentDelivery/ContentDownloadManager.cs', group: 'C# Scripts', language: 'csharp', content: csCdManager },
  { id: 'cs-bval', title: 'BuildValidation.cs', path: 'BuildScripts/Editor/BuildValidation.cs', group: 'C# Scripts', language: 'csharp', content: csBuildVal },
  { id: 'cs-band', title: 'BuildAndroid.cs', path: 'BuildScripts/Editor/BuildAndroid.cs', group: 'C# Scripts', language: 'csharp', content: csBuildAndroid },
  { id: 'cs-bwin', title: 'BuildWindows.cs', path: 'BuildScripts/Editor/BuildWindows.cs', group: 'C# Scripts', language: 'csharp', content: typeof csBuildWindows === 'string' ? csBuildWindows : '' },

  { id: 'json-addr', title: 'addressables-groups.json', path: 'ContentDelivery/ReleaseConfig/addressables-groups.json', group: 'JSON Configs', language: 'json', content: jsonAddrRaw },
  { id: 'json-rel', title: 'release-config.json', path: 'ContentDelivery/ReleaseConfig/release-config.json', group: 'JSON Configs', language: 'json', content: jsonReleaseRaw },
  { id: 'json-urp', title: 'urp-platform-profiles.json', path: 'ContentDelivery/ReleaseConfig/urp-platform-profiles.json', group: 'JSON Configs', language: 'json', content: jsonUrpRaw },
  { id: 'json-man', title: 'content-manifest.template.json', path: 'ContentDelivery/Manifests/content-manifest.template.json', group: 'JSON Configs', language: 'json', content: jsonManifestRaw },
];

export interface EnvCheckItem {
  tool: string;
  status: 'Available' | 'Missing';
  detail: string;
  impact: string;
}

export const ENVIRONMENT_CHECKS: EnvCheckItem[] = [
  { tool: 'Node.js / npm / Python 3', status: 'Available', detail: 'Installed in container', impact: 'JSON/YAML checks, pure-logic tests, web portal' },
  { tool: 'Git', status: 'Available', detail: '/usr/bin/git (no .git repo yet)', impact: 'Repository not initialized locally' },
  { tool: 'Network (GitHub HTTPS)', status: 'Available', detail: 'HTTP/2 200', impact: 'Verified official external asset URLs' },
  { tool: 'RAM / Disk', status: 'Available', detail: '4.0 GiB RAM / 252 GiB free', impact: 'Below 16 GiB RAM recommendation for Unity IL2CPP' },
  { tool: 'Unity 6 LTS Editor', status: 'Missing', detail: 'Not installed', impact: 'Blocks .meta, URP assets, C# compile, APK/EXE builds' },
  { tool: 'Blender', status: 'Missing', detail: 'Not installed', impact: 'Blocks .rbxm/.rbxmx conversion & mesh auditing' },
  { tool: '.NET / Mono SDK', status: 'Missing', detail: 'Not installed', impact: 'Blocks offline C# syntax/compile checks' },
  { tool: 'Java / Gradle / Android SDK / ADB', status: 'Missing', detail: 'Not installed', impact: 'Blocks APK packaging, signing, and device install' },
  { tool: 'Git LFS', status: 'Missing', detail: 'Not installed', impact: 'Required before committing large 3D/audio source files' },
];

export interface QualityGateItem {
  id: string;
  phase: 'Phase 0' | 'Release';
  requirement: string;
  status: 'Verified' | 'Draft Ready' | 'Blocked' | 'Unverified';
  note: string;
}

export const QUALITY_GATES: QualityGateItem[] = [
  { id: 'P0-01', phase: 'Phase 0', requirement: 'Arsitektur proyek terdokumentasi', status: 'Verified', note: 'PROJECT_ARCHITECTURE.md & TECHNICAL_SPECIFICATION.md' },
  { id: 'P0-02', phase: 'Phase 0', requirement: 'Struktur folder & keterbatasan dijelaskan', status: 'Verified', note: 'Assets/_Project blueprint dibuat; Unity project belum ada' },
  { id: 'P0-03', phase: 'Phase 0', requirement: 'Dependency telah diidentifikasi', status: 'Draft Ready', note: 'Daftar package Unity 6 tercatat; resolusi UPM menunggu Editor' },
  { id: 'P0-04', phase: 'Phase 0', requirement: 'URP Windows & Android direncanakan', status: 'Verified', note: 'urp-platform-profiles.json tervalidasi' },
  { id: 'P0-05', phase: 'Phase 0', requirement: 'Asset pipeline & evaluasi Roblox jelas', status: 'Verified', note: 'ASSET_PIPELINE.md (wajib Blender -> FBX/glTF)' },
  { id: 'P0-06', phase: 'Phase 0', requirement: 'Asset Registry tersedia tanpa URL palsu', status: 'Verified', note: '16 entri resmi terverifikasi; status jujur Not Downloaded' },
  { id: 'P0-07', phase: 'Phase 0', requirement: 'Roadmap Phase 0–9 tersedia', status: 'Verified', note: 'DEVELOPMENT_ROADMAP.md' },
  { id: 'P0-08', phase: 'Phase 0', requirement: 'Kompilasi & validasi Unity Editor', status: 'Blocked', note: 'Unity 6 LTS Editor tidak tersedia di container' },
  { id: 'P0-09', phase: 'Phase 0', requirement: 'Zero Phase 1 gameplay dimulai lebih awal', status: 'Verified', note: 'Hanya interface/kontrak C# Phase 0' },
  { id: 'RL-01', phase: 'Release', requirement: 'Local vs Remote Addressables terpisah', status: 'Verified', note: 'Lolos validator: 0 cycle, 0 startup-remote violation' },
  { id: 'RL-02', phase: 'Release', requirement: 'Content Manager validasi SHA-256 & atomik', status: 'Draft Ready', note: 'Logika lolos unit test TS; C# belum dikompilasi Unity' },
  { id: 'RL-03', phase: 'Release', requirement: 'Workflow APK / Win64 / Content YAML siap', status: 'Draft Ready', note: 'Perlu pin commit SHA asli & GitHub Secrets' },
  { id: 'RL-04', phase: 'Release', requirement: 'Actual APK build & uji perangkat fisik', status: 'Unverified', note: 'Menunggu repositori Unity + runner CI / perangkat Android' },
  { id: 'RL-05', phase: 'Release', requirement: 'Windows x64 actual build & runtime test', status: 'Unverified', note: 'Menunggu repositori Unity + runner CI' },
];

export interface AssetRegistryEntry {
  id: string;
  name: string;
  category: string;
  source: string;
  url: string;
  license: string;
  format: string;
  size: string;
  unityCompat: string;
  downloadStatus: 'Not Downloaded' | 'Downloaded';
  importStatus: 'Not Imported' | 'Imported';
  integrationStatus: 'Pending' | 'Evaluated Only' | 'Integrated';
}

export const INITIAL_ASSET_REGISTRY: AssetRegistryEntry[] = [
  { id: 'ENV-001', name: 'British Town Exterior & Street Props', category: 'Bangunan / Kota Inggris', source: 'Fab', url: 'https://www.fab.com', license: 'Fab Standard / CC (verify per item)', format: 'FBX / GLB', size: 'TBD (≤ 250 MB raw)', unityCompat: 'Needs Verification', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Pending' },
  { id: 'ENV-002', name: 'Modular Laboratory Interior Kit', category: 'Laboratorium Realistis', source: 'Unity Asset Store', url: 'https://assetstore.unity.com', license: 'Unity EULA (verify per item)', format: 'UnityPackage / FBX', size: 'TBD (≤ 300 MB raw)', unityCompat: 'URP 6 Check Required', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Pending' },
  { id: 'ENV-003', name: 'PBR Concrete, Steel, Tile & Glass', category: 'Material / Tekstur Lab', source: 'ambientCG', url: 'https://ambientcg.com', license: 'CC0 1.0 Public Domain', format: 'PNG / JPG (1K–2K)', size: 'TBD (5–25 MB / set)', unityCompat: 'Native PBR (MaskMap)', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Pending' },
  { id: 'ENV-004', name: 'Indoor Lab HDRI Lighting & Props', category: 'HDRI / Props Realistis', source: 'Poly Haven', url: 'https://polyhaven.com', license: 'CC0 1.0 Public Domain', format: 'EXR / HDR / glTF', size: 'TBD (5–40 MB / asset)', unityCompat: 'Native URP Probe', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Pending' },
  { id: 'PRP-001', name: 'Medical Equipment & Lab Apparatus', category: 'Peralatan Laboratorium', source: 'Sketchfab', url: 'https://sketchfab.com', license: 'CC0 / CC BY (verify per item)', format: 'glTF / FBX / OBJ', size: 'TBD (≤ 15 MB / prop)', unityCompat: 'Topology & LOD Audit', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Pending' },
  { id: 'PRP-002', name: 'Computers, CCTV, Servers & Panels', category: 'Elektronik / Komputer', source: 'Sketchfab', url: 'https://sketchfab.com', license: 'CC0 / CC BY (verify per item)', format: 'glTF / FBX', size: 'TBD (≤ 10 MB / prop)', unityCompat: 'UV2 & Material Remap', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Pending' },
  { id: 'PRP-003', name: 'Lab Furniture & Containment Fixtures', category: 'Furnitur / Props', source: 'Poly Haven', url: 'https://polyhaven.com', license: 'CC0 1.0 Public Domain', format: 'glTF / FBX', size: 'TBD (≤ 20 MB / asset)', unityCompat: 'Native', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Pending' },
  { id: 'CHR-001', name: 'Jee Miko Realistic Humanoid Base', category: 'Karakter Utama', source: 'Fab', url: 'https://www.fab.com', license: 'Fab Standard (verify per item)', format: 'FBX / GLB', size: 'TBD (18k–35k tris)', unityCompat: 'Humanoid Rig Check', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Pending' },
  { id: 'CHR-002', name: 'Sintya Realistic Humanoid + Blendshapes', category: 'Karakter Utama / AI', source: 'Unity Asset Store', url: 'https://assetstore.unity.com', license: 'Unity EULA (verify per item)', format: 'UnityPackage / FBX', size: 'TBD (20k–35k tris)', unityCompat: 'Blendshape & Rig Check', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Pending' },
  { id: 'ANM-001', name: 'Locomotion, Crouch, Interact & Horror Anims', category: 'Animasi Karakter', source: 'Mixamo', url: 'https://www.mixamo.com', license: 'Adobe Mixamo Terms', format: 'FBX (Humanoid)', size: 'TBD (0.5–3 MB / clip)', unityCompat: 'Native Retarget', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Pending' },
  { id: 'AUD-001', name: 'Lab Ambience, Hum & Horror Foley', category: 'Audio Lingkungan / SFX', source: 'Freesound', url: 'https://freesound.org', license: 'CC0 / CC BY (verify per file)', format: 'WAV / FLAC / OGG', size: 'TBD (≤ 180 MB raw)', unityCompat: 'Native (Vorbis)', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Pending' },
  { id: 'AUD-002', name: 'Footsteps, Doors & Medical Monitor', category: 'SFX Gameplay', source: 'Freesound', url: 'https://freesound.org', license: 'CC0 / CC BY (verify per file)', format: 'WAV', size: 'TBD (≤ 60 MB raw)', unityCompat: 'Native (Mono 3D)', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Pending' },
  { id: 'TOL-001', name: 'Roblox File Format Parser (.rbxm/.rbxmx)', category: 'Tool Evaluasi', source: 'GitHub', url: 'https://github.com/MaximumADHD/Roblox-File-Format', license: 'Verify repo LICENSE', format: 'C# Library', size: 'Source repo', unityCompat: 'Indirect (DOM only)', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Evaluated Only' },
  { id: 'TOL-002', name: 'Blender Animations Plugin (Roblox Rig)', category: 'Tool Evaluasi', source: 'GitHub', url: 'https://github.com/Cautioned/Blender-Animations-Plugin', license: 'Verify repo LICENSE', format: 'Python / Lua', size: 'Source repo', unityCompat: 'Indirect (via Blender)', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Evaluated Only' },
  { id: 'TOL-003', name: 'RBX Toolbox Blender Addon', category: 'Tool Evaluasi', source: 'GitHub', url: 'https://github.com/Gl2imm/RBX_Toolbox', license: 'Verify repo LICENSE', format: 'Python', size: 'Source repo', unityCompat: 'Indirect (via Blender)', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Evaluated Only' },
  { id: 'TOL-004', name: 'Official Roblox Blender Plugin', category: 'Tool Referensi', source: 'GitHub', url: 'https://github.com/Roblox/roblox-blender-plugin', license: 'MIT License', format: 'Python', size: 'Source repo', unityCompat: 'Indirect (pipeline ref)', downloadStatus: 'Not Downloaded', importStatus: 'Not Imported', integrationStatus: 'Evaluated Only' },
];

export interface TreeNode {
  name: string;
  type: 'dir' | 'file';
  note?: string;
  children?: TreeNode[];
}

export const PROJECT_TREE: TreeNode[] = [
  {
    name: 'Assets/',
    type: 'dir',
    children: [
      {
        name: '_Project/',
        type: 'dir',
        children: [
          { name: 'Art/', type: 'dir', note: 'Characters, Environments, Props, Materials, Textures, VFX' },
          { name: 'Audio/', type: 'dir', note: 'Ambience, Music, SFX, Voice' },
          { name: 'Characters/', type: 'dir', note: 'JeeMiko, Sintya' },
          { name: 'Gameplay/', type: 'dir', note: 'Interaction, Inventory, Research, Experiments, Objectives, Survival' },
          { name: 'AI/', type: 'dir', note: 'SintyaAI, AnomalyDirector, Perception' },
          {
            name: 'Systems/',
            type: 'dir',
            children: [
              { name: 'Core/IMoirContracts.cs', type: 'file', note: 'Phase 0 interfaces only' },
              { name: 'ContentDelivery/ContentDeliveryContracts.cs', type: 'file', note: 'Hybrid pack schemas' },
              { name: 'ContentDelivery/ContentDownloadManager.cs', type: 'file', note: 'Atomic SHA-256 installer' },
              { name: 'Save / Audio / Dialogue / Events / GameManager', type: 'dir' },
            ],
          },
          { name: 'UI/', type: 'dir', note: 'MainMenu, HUD, Inventory, Research, MobileControls, Settings, PC, Android' },
          { name: 'Scenes/', type: 'dir', note: 'Boot, MainMenu, Prologue, Laboratory, Basement, Ending' },
        ],
      },
      { name: 'ThirdParty/', type: 'dir', note: 'Imported verified assets' },
      { name: 'Settings/', type: 'dir', note: 'Target URP assets (pending Unity)' },
    ],
  },
  {
    name: 'BuildScripts/Editor/',
    type: 'dir',
    children: [
      { name: 'BuildValidation.cs', type: 'file', note: 'Pre-build checks & secret scan' },
      { name: 'BuildAndroid.cs', type: 'file', note: 'ARM64 IL2CPP APK builder' },
      { name: 'BuildWindows.cs', type: 'file', note: 'StandaloneWindows64 builder' },
    ],
  },
  {
    name: 'ContentDelivery/',
    type: 'dir',
    children: [
      { name: 'Manifests/content-manifest.template.json', type: 'file', note: 'Template remote manifest' },
      { name: 'ReleaseConfig/addressables-groups.json', type: 'file', note: 'Local vs Remote pack groups' },
      { name: 'ReleaseConfig/release-config.json', type: 'file', note: 'Versioning & targets' },
      { name: 'ReleaseConfig/urp-platform-profiles.json', type: 'file', note: 'Windows & Android URP specs' },
    ],
  },
  {
    name: '.github/workflows/',
    type: 'dir',
    children: [
      { name: 'android-build.yml', type: 'file', note: 'GameCI APK + SHA-256 + Release' },
      { name: 'windows-build.yml', type: 'file', note: 'GameCI Win64 build & zip' },
      { name: 'content-build.yml', type: 'file', note: 'Addressables ServerData build' },
    ],
  },
  { name: 'Documentation/', type: 'dir', note: '13 required Phase 0 & Packaging reports' },
  { name: 'Packages/README.md', type: 'file', note: 'Awaiting Unity 6 LTS UPM manifest' },
  { name: 'ProjectSettings/README.md', type: 'file', note: 'Awaiting Unity 6 LTS ProjectVersion.txt' },
];
