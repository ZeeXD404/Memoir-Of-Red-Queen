import { useMemo, useState } from 'react';
import { INITIAL_ADDRESSABLES_CONFIG } from '../data/projectSources';
import { validateAddressablesConfig, type AddressablesGroup } from '../lib/addressablesValidator';
import {
  computeRequiredStorageBytes,
  simulateAtomicInstall,
  type SimPackOutcome,
  type SimPackRequest,
} from '../lib/contentManagerSim';
import { CheckCircle2, XCircle, AlertTriangle, Play, RotateCcw } from 'lucide-react';

export function PackagingView() {
  const [groups, setGroups] = useState<AddressablesGroup[]>(() =>
    INITIAL_ADDRESSABLES_CONFIG.groups.map((g) => ({ ...g }))
  );

  // Fault simulator controls
  const remoteGroups = groups.filter((g) => g.placement === 'Remote');
  const [selectedPackId, setSelectedPackId] = useState<string>(
    remoteGroups[0]?.name ?? 'env_laboratory_core'
  );
  const [freeStorageMb, setFreeStorageMb] = useState<number>(800);
  const [faultMode, setFaultMode] = useState<SimPackRequest['injectFault']>('none');
  const [simOutcome, setSimOutcome] = useState<SimPackOutcome | null>(null);

  const report = useMemo(
    () =>
      validateAddressablesConfig({
        ...INITIAL_ADDRESSABLES_CONFIG,
        groups,
      }),
    [groups]
  );

  const activePack = groups.find((g) => g.name === selectedPackId) ?? groups[0];
  const requiredMb = Math.ceil(
    computeRequiredStorageBytes((activePack?.estimatedSizeMb ?? 200) * 1024 * 1024) / (1024 * 1024)
  );

  function togglePlacement(name: string) {
    setGroups((prev) =>
      prev.map((g) =>
        g.name === name ? { ...g, placement: g.placement === 'Local' ? 'Remote' : 'Local' } : g
      )
    );
  }

  function resetGroups() {
    setGroups(INITIAL_ADDRESSABLES_CONFIG.groups.map((g) => ({ ...g })));
  }

  function runSimulation() {
    if (!activePack) return;
    const result = simulateAtomicInstall({
      packId: activePack.name,
      version: '0.2.0',
      minAppVersion: faultMode === 'version_mismatch' ? '0.9.0' : '0.1.0',
      currentAppVersion: '0.1.0',
      sizeBytes: activePack.estimatedSizeMb * 1024 * 1024,
      availableStorageBytes: freeStorageMb * 1024 * 1024,
      previouslyInstalledVersion: '0.1.0',
      injectFault: faultMode,
    });
    setSimOutcome(result);
  }

  const maxBar = Math.max(400, report.estimatedCoreApkMb, INITIAL_ADDRESSABLES_CONFIG.targetCoreApkBandMb.max + 60);
  const apkWidthPct = Math.min(100, (report.estimatedCoreApkMb / maxBar) * 100);
  const minMarkPct = (INITIAL_ADDRESSABLES_CONFIG.targetCoreApkBandMb.min / maxBar) * 100;
  const maxMarkPct = (INITIAL_ADDRESSABLES_CONFIG.targetCoreApkBandMb.max / maxBar) * 100;

  return (
    <div className="space-y-8">
      <div className="flex flex-wrap items-end justify-between gap-4 border-b border-white/10 pb-5">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight text-white">
            Hybrid APK Budget & Atomic Content Manager
          </h1>
          <p className="mt-1.5 max-w-3xl text-sm text-slate-400">
            Toggle Addressables groups between Local (Core APK) and Remote to verify startup safety,
            circular dependencies, and the 200–300 MB APK planning target. Run fault simulations
            against the exact 8-step installation state machine.
          </p>
        </div>
        <button
          type="button"
          onClick={resetGroups}
          className="inline-flex items-center gap-2 border border-white/15 bg-[#12151B] px-3.5 py-2 text-xs font-medium text-slate-100 hover:bg-[#1B2029] whitespace-nowrap shrink-0 cursor-pointer"
        >
          <RotateCcw className="h-3.5 w-3.5" aria-hidden="true" />
          Reset Baseline
        </button>
      </div>

      {/* Budget Summary Bar */}
      <section className="border border-white/10 bg-[#12151B] p-6 space-y-4">
        <div className="flex flex-wrap items-baseline justify-between gap-4">
          <div>
            <p className="text-xs text-slate-400">Estimated Core APK (Local Groups + {INITIAL_ADDRESSABLES_CONFIG.estimatedUnityRuntimeOverheadMb} MB IL2CPP Runtime)</p>
            <p className="mt-1 font-mono text-2xl font-semibold text-white tabular-nums">
              {report.estimatedCoreApkMb} MB
              <span className="ml-3 text-xs font-sans font-normal text-slate-400">
                Total game: {report.totalGameMb.toLocaleString()} MB · Remote: {report.remoteGroupsMb.toLocaleString()} MB
              </span>
            </p>
          </div>
          <div className="text-xs font-medium">
            {report.isValid && report.withinTargetBand ? (
              <span className="inline-flex items-center gap-1.5 text-emerald-400">
                <CheckCircle2 className="h-4 w-4" aria-hidden="true" />
                Valid & Within 200–300 MB Band
              </span>
            ) : !report.isValid ? (
              <span className="inline-flex items-center gap-1.5 text-red-400">
                <XCircle className="h-4 w-4" aria-hidden="true" />
                Configuration Violation Detected
              </span>
            ) : (
              <span className="inline-flex items-center gap-1.5 text-amber-400">
                <AlertTriangle className="h-4 w-4" aria-hidden="true" />
                Outside 200–300 MB Planning Band
              </span>
            )}
          </div>
        </div>

        {/* Visual gauge */}
        <div className="relative h-6 w-full bg-[#0B0D10] border border-white/10">
          <div
            className={`h-full transition-all duration-200 ${
              !report.isValid ? 'bg-red-700' : report.withinTargetBand ? 'bg-emerald-600/80' : 'bg-amber-600/80'
            }`}
            style={{ width: `${apkWidthPct}%` }}
          />
          <div
            className="absolute inset-y-0 border-l border-dashed border-white/50"
            style={{ left: `${minMarkPct}%` }}
            title="200 MB min target"
          />
          <div
            className="absolute inset-y-0 border-l border-dashed border-white/50"
            style={{ left: `${maxMarkPct}%` }}
            title="300 MB max target"
          />
        </div>
        <div className="flex justify-between font-mono text-[11px] text-slate-400 tabular-nums">
          <span>0 MB</span>
          <span>Target: 200–300 MB</span>
          <span>{maxBar} MB</span>
        </div>

        {(report.startupRemoteViolations.length > 0 || report.circularDependencies.length > 0) && (
          <div className="border border-red-500/40 bg-red-950/30 p-3 text-xs text-red-200 space-y-1">
            {report.startupRemoteViolations.length > 0 && (
              <div>Startup-required group moved to Remote (breaks offline boot): {report.startupRemoteViolations.join(', ')}</div>
            )}
            {report.circularDependencies.length > 0 && (
              <div>Circular dependency: {report.circularDependencies.join('; ')}</div>
            )}
          </div>
        )}
      </section>

      <div className="grid grid-cols-1 gap-8 lg:grid-cols-12">
        {/* Interactive Group Table */}
        <section className="lg:col-span-7 border border-white/10 bg-[#12151B]">
          <div className="border-b border-white/10 px-5 py-4">
            <h2 className="text-base font-semibold text-white">Addressables Groups</h2>
            <p className="mt-1 text-xs text-slate-400">
              Click placement toggle to test hybrid partitioning impact live
            </p>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="border-b border-white/10 text-slate-400">
                <tr>
                  <th className="px-4 py-3 font-medium">Group</th>
                  <th className="px-3 py-3 font-medium text-right">Est. Size</th>
                  <th className="px-3 py-3 font-medium">Startup</th>
                  <th className="px-4 py-3 font-medium">Placement</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-white/5">
                {groups.map((group) => (
                  <tr key={group.name} className="hover:bg-white/[0.02]">
                    <td className="px-4 py-3">
                      <div className="font-mono font-medium text-slate-100">{group.name}</div>
                      <div className="mt-0.5 text-slate-400">
                        {group.compression} · {group.packStrategy}
                        {group.dependencies.length > 0 ? ` · deps: ${group.dependencies.join(', ')}` : ''}
                      </div>
                    </td>
                    <td className="px-3 py-3 text-right font-mono text-slate-200 tabular-nums whitespace-nowrap">
                      {group.estimatedSizeMb} MB
                    </td>
                    <td className="px-3 py-3 text-slate-300 whitespace-nowrap">
                      {group.requiredAtStartup ? 'Required' : 'Optional'}
                    </td>
                    <td className="px-4 py-3 whitespace-nowrap">
                      <button
                        type="button"
                        onClick={() => togglePlacement(group.name)}
                        aria-label={`Switch ${group.name} between Local and Remote`}
                        className={`border px-2.5 py-1 text-xs font-medium transition-colors cursor-pointer ${
                          group.placement === 'Local'
                            ? 'border-white/20 bg-[#1F2530] text-white hover:bg-[#2A3240]'
                            : 'border-white/10 bg-[#0B0D10] text-slate-300 hover:border-white/25'
                        }`}
                      >
                        {group.placement}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>

        {/* Atomic Content Manager Fault Simulator */}
        <section className="lg:col-span-5 border border-white/10 bg-[#12151B] flex flex-col">
          <div className="border-b border-white/10 px-5 py-4">
            <h2 className="text-base font-semibold text-white">Atomic Install Fault Simulator</h2>
            <p className="mt-1 text-xs text-slate-400">
              Pure state-machine verification of <span className="font-mono">ContentDownloadManager.cs</span>
            </p>
          </div>
          <div className="p-5 space-y-4">
            <label className="block text-xs text-slate-300">
              Target Content Pack
              <select
                value={selectedPackId}
                onChange={(e) => setSelectedPackId(e.target.value)}
                className="mt-1.5 w-full border border-white/15 bg-[#0B0D10] px-3 py-2 text-sm text-white focus:border-red-500 focus:outline-none"
              >
                {groups.map((g) => (
                  <option key={g.name} value={g.name}>
                    {g.name} ({g.estimatedSizeMb} MB · {g.placement})
                  </option>
                ))}
              </select>
            </label>

            <label className="block text-xs text-slate-300">
              <div className="flex justify-between">
                <span>Available Device Storage</span>
                <span className="font-mono tabular-nums text-slate-200">
                  {freeStorageMb} MB (req: {requiredMb} MB)
                </span>
              </div>
              <input
                type="range"
                min={100}
                max={1500}
                step={25}
                value={freeStorageMb}
                onChange={(e) => setFreeStorageMb(Number(e.target.value))}
                className="mt-2 w-full accent-[#B91C1C]"
              />
            </label>

            <label className="block text-xs text-slate-300">
              Inject Failure Condition
              <select
                value={faultMode}
                onChange={(e) => setFaultMode(e.target.value as SimPackRequest['injectFault'])}
                className="mt-1.5 w-full border border-white/15 bg-[#0B0D10] px-3 py-2 text-sm text-white focus:border-red-500 focus:outline-none"
              >
                <option value="none">None (happy path)</option>
                <option value="checksum_mismatch">SHA-256 Checksum Mismatch</option>
                <option value="network_drop">Network Drop (after 3 retries)</option>
                <option value="size_mismatch">Bundle Byte Length Mismatch</option>
                <option value="version_mismatch">Incompatible App Version</option>
              </select>
            </label>

            <button
              type="button"
              onClick={runSimulation}
              className="w-full inline-flex items-center justify-center gap-2 bg-[#B91C1C] px-4 py-2.5 text-sm font-medium text-white transition-colors hover:bg-[#991B1B] cursor-pointer"
            >
              <Play className="h-4 w-4" aria-hidden="true" />
              Run 8-Step Install Check
            </button>

            {simOutcome && (
              <div className="border border-white/10 bg-[#0B0D10] p-4 space-y-3">
                <div className="flex items-center justify-between text-xs font-medium">
                  <span className={simOutcome.success ? 'text-emerald-400' : 'text-red-400'}>
                    Final: {simOutcome.finalStatus}
                  </span>
                  <span className="font-mono text-slate-300 tabular-nums">
                    Active: v{simOutcome.activeVersionAfter ?? 'none'} · Manifest: {simOutcome.manifestUpdated ? 'updated' : 'unchanged'}
                  </span>
                </div>
                <ol className="space-y-2 text-xs">
                  {simOutcome.logs.map((entry) => (
                    <li key={entry.step} className="flex items-start gap-2.5">
                      <span className={`font-mono tabular-nums shrink-0 ${entry.ok ? 'text-emerald-400' : 'text-red-400'}`}>
                        {entry.step}.
                      </span>
                      <span className="text-slate-300">{entry.detail}</span>
                    </li>
                  ))}
                </ol>
              </div>
            )}
          </div>
        </section>
      </div>
    </div>
  );
}
