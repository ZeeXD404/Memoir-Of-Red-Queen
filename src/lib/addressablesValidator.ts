export interface AddressablesGroup {
  name: string;
  placement: 'Local' | 'Remote';
  packStrategy: 'PackTogether' | 'PackSeparately';
  compression: 'LZ4' | 'LZ4HC' | 'Uncompressed';
  requiredAtStartup: boolean;
  estimatedSizeMb: number;
  contents: string[];
  dependencies: string[];
}

export interface AddressablesConfig {
  schemaVersion: number;
  buildRemoteCatalog: boolean;
  bundleNamingMode: string;
  estimatedUnityRuntimeOverheadMb: number;
  targetCoreApkBandMb: { min: number; max: number };
  groups: AddressablesGroup[];
}

export interface AddressablesValidationReport {
  localGroupsMb: number;
  remoteGroupsMb: number;
  estimatedCoreApkMb: number;
  totalGameMb: number;
  withinTargetBand: boolean;
  circularDependencies: string[];
  missingDependencies: string[];
  startupRemoteViolations: string[];
  isValid: boolean;
}

export function detectCircularDependencies(groups: AddressablesGroup[]): string[] {
  const byName = new Map(groups.map((g) => [g.name, g]));
  const visiting = new Set<string>();
  const visited = new Set<string>();
  const cycles: string[] = [];

  function dfs(name: string, stack: string[]) {
    if (visiting.has(name)) {
      const idx = stack.indexOf(name);
      cycles.push([...stack.slice(idx), name].join(' -> '));
      return;
    }
    if (visited.has(name)) return;
    visiting.add(name);
    const node = byName.get(name);
    if (node) {
      for (const dep of node.dependencies) {
        dfs(dep, [...stack, name]);
      }
    }
    visiting.delete(name);
    visited.add(name);
  }

  for (const group of groups) {
    if (!visited.has(group.name)) {
      dfs(group.name, []);
    }
  }
  return cycles;
}

export function validateAddressablesConfig(config: AddressablesConfig): AddressablesValidationReport {
  const byName = new Map(config.groups.map((g) => [g.name, g]));
  const localGroupsMb = config.groups
    .filter((g) => g.placement === 'Local')
    .reduce((sum, g) => sum + g.estimatedSizeMb, 0);
  const remoteGroupsMb = config.groups
    .filter((g) => g.placement === 'Remote')
    .reduce((sum, g) => sum + g.estimatedSizeMb, 0);
  const estimatedCoreApkMb = localGroupsMb + config.estimatedUnityRuntimeOverheadMb;
  const totalGameMb = estimatedCoreApkMb + remoteGroupsMb;

  const missingDependencies: string[] = [];
  const startupRemoteViolations: string[] = [];

  for (const group of config.groups) {
    if (group.requiredAtStartup && group.placement === 'Remote') {
      startupRemoteViolations.push(group.name);
    }
    for (const dep of group.dependencies) {
      if (!byName.has(dep)) {
        missingDependencies.push(`${group.name} -> ${dep}`);
      }
    }
  }

  const circularDependencies = detectCircularDependencies(config.groups);
  const withinTargetBand =
    estimatedCoreApkMb >= config.targetCoreApkBandMb.min &&
    estimatedCoreApkMb <= config.targetCoreApkBandMb.max;

  const isValid =
    circularDependencies.length === 0 &&
    missingDependencies.length === 0 &&
    startupRemoteViolations.length === 0;

  return {
    localGroupsMb,
    remoteGroupsMb,
    estimatedCoreApkMb,
    totalGameMb,
    withinTargetBand,
    circularDependencies,
    missingDependencies,
    startupRemoteViolations,
    isValid,
  };
}
