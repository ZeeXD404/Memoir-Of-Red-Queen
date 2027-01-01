import { useState } from 'react';
import {
  ENVIRONMENT_CHECKS,
  INITIAL_ADDRESSABLES_CONFIG,
  QUALITY_GATES,
  RELEASE_CONFIG,
} from '../data/projectSources';
import { validateAddressablesConfig } from '../lib/addressablesValidator';
import { ArrowRight, CheckCircle2, AlertTriangle, XCircle, Clock } from 'lucide-react';

interface OverviewViewProps {
  onNavigate: (tab: 'overview' | 'architecture' | 'assets' | 'packaging' | 'documents') => void;
}

const BANNER_SRC = '/src/assets/images/red_queen_lab_banner_1798834280316.jpg';

export function OverviewView({ onNavigate }: OverviewViewProps) {
  const [bannerError, setBannerError] = useState(false);
  const [gateFilter, setGateFilter] = useState<'All' | 'Phase 0' | 'Release'>('All');

  const addrReport = validateAddressablesConfig(INITIAL_ADDRESSABLES_CONFIG);
  const missingTools = ENVIRONMENT_CHECKS.filter((c) => c.status === 'Missing').length;
  const verifiedGates = QUALITY_GATES.filter((g) => g.status === 'Verified').length;
  const filteredGates =
    gateFilter === 'All' ? QUALITY_GATES : QUALITY_GATES.filter((g) => g.phase === gateFilter);

  return (
    <div className="space-y-10">
      {/* Hero Banner */}
      <section className="relative overflow-hidden border border-white/10 bg-[#12151B]">
        {!bannerError ? (
          <img
            src={BANNER_SRC}
            alt="Underground British research laboratory corridor with neural observation bay"
            referrerPolicy="no-referrer"
            onError={() => setBannerError(true)}
            className="absolute inset-0 h-full w-full object-cover object-center opacity-75"
          />
        ) : (
          <div className="absolute inset-0 bg-gradient-to-br from-[#161A22] via-[#0B0D10] to-[#261114]" />
        )}
        <div className="absolute inset-0 bg-gradient-to-t from-[#0B0D10] via-[#0B0D10]/75 to-[#0B0D10]/25" />
        <div className="relative z-10 flex min-h-[340px] flex-col justify-end p-6 md:min-h-[380px] md:p-10">
          <p className="mb-2 text-xs font-medium tracking-wide text-slate-300">
            Unity 6 LTS Blueprint · Windows PC & Android · Universal Render Pipeline
          </p>
          <h1 className="max-w-3xl text-balance text-2xl font-semibold tracking-tight text-white sm:text-3xl md:text-4xl">
            Phase 0 Architecture & Hybrid Release Foundation
          </h1>
          <p className="mt-3 max-w-2xl text-sm leading-relaxed text-slate-300 md:text-[15px]">
            Environment audit confirms this workspace is a Node/React container without Unity 6 Editor,
            Blender, or Android SDK. All Phase 0 documentation, C# contracts, hybrid Addressables configs,
            and CI/CD workflows are staged honestly without fabricated build claims.
          </p>
          <div className="mt-6 flex flex-wrap items-center gap-3">
            <button
              type="button"
              onClick={() => onNavigate('packaging')}
              className="inline-flex items-center gap-2 bg-[#B91C1C] px-4 py-2.5 text-sm font-medium text-white transition-colors hover:bg-[#991B1B] whitespace-nowrap shrink-0 cursor-pointer"
            >
              Inspect Packaging Budget
              <ArrowRight className="h-4 w-4" aria-hidden="true" />
            </button>
            <button
              type="button"
              onClick={() => onNavigate('documents')}
              className="inline-flex items-center gap-2 border border-white/15 bg-[#12151B]/90 px-4 py-2.5 text-sm font-medium text-slate-100 transition-colors hover:border-white/30 hover:bg-[#1A1F28] whitespace-nowrap shrink-0 cursor-pointer"
            >
              Open 13 Reports & Workflows
            </button>
          </div>
        </div>
      </section>

      {/* 4-column flat metric strip with symmetric hairline grid */}
      <section className="grid grid-cols-2 gap-px border border-white/10 bg-white/10 md:grid-cols-4">
        <div className="bg-[#12151B] p-5">
          <p className="text-xs text-slate-400">Planned Core APK</p>
          <p className="mt-1.5 font-mono text-2xl font-semibold text-white tabular-nums">
            {addrReport.estimatedCoreApkMb} MB
          </p>
          <p className="mt-1 text-xs text-slate-400">
            Target {RELEASE_CONFIG.android.targetCoreApkMinMb}–{RELEASE_CONFIG.android.targetCoreApkMaxMb} MB (unbuilt)
          </p>
        </div>
        <div className="bg-[#12151B] p-5">
          <p className="text-xs text-slate-400">Remote Addressables</p>
          <p className="mt-1.5 font-mono text-2xl font-semibold text-white tabular-nums">
            {addrReport.remoteGroupsMb.toLocaleString()} MB
          </p>
          <p className="mt-1 text-xs text-slate-400">6 optional / chapter packs</p>
        </div>
        <div className="bg-[#12151B] p-5">
          <p className="text-xs text-slate-400">Quality Gates Verified</p>
          <p className="mt-1.5 font-mono text-2xl font-semibold text-white tabular-nums">
            {verifiedGates} / {QUALITY_GATES.length}
          </p>
          <p className="mt-1 text-xs text-slate-400">Remaining blocked on Unity</p>
        </div>
        <div className="bg-[#12151B] p-5">
          <p className="text-xs text-slate-400">Missing Local Tools</p>
          <p className="mt-1.5 font-mono text-2xl font-semibold text-red-400 tabular-nums">
            {missingTools}
          </p>
          <p className="mt-1 text-xs text-slate-400">Unity, Blender, .NET, SDK, LFS</p>
        </div>
      </section>

      {/* Two-column audit tables */}
      <div className="grid grid-cols-1 gap-8 lg:grid-cols-12">
        {/* Environment Inspection */}
        <section className="lg:col-span-5 border border-white/10 bg-[#12151B]">
          <div className="border-b border-white/10 px-5 py-4">
            <h2 className="text-base font-semibold text-white">Workspace Inspection Results</h2>
            <p className="mt-1 text-xs text-slate-400">
              Actual capabilities verified inside <span className="font-mono text-slate-300">/app/applet</span>
            </p>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-white/10 text-xs text-slate-400">
                <tr>
                  <th className="px-5 py-3 font-medium">Tool / Resource</th>
                  <th className="px-3 py-3 font-medium">Status</th>
                  <th className="px-5 py-3 font-medium">Impact</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-white/5 text-xs">
                {ENVIRONMENT_CHECKS.map((item) => (
                  <tr key={item.tool} className="hover:bg-white/[0.02]">
                    <td className="px-5 py-3 align-top">
                      <div className="font-medium text-slate-100">{item.tool}</div>
                      <div className="mt-0.5 text-slate-400">{item.detail}</div>
                    </td>
                    <td className="px-3 py-3 align-top whitespace-nowrap">
                      {item.status === 'Available' ? (
                        <span className="inline-flex items-center gap-1.5 text-emerald-400">
                          <CheckCircle2 className="h-3.5 w-3.5" aria-hidden="true" />
                          Available
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1.5 text-red-400">
                          <XCircle className="h-3.5 w-3.5" aria-hidden="true" />
                          Missing
                        </span>
                      )}
                    </td>
                    <td className="px-5 py-3 align-top text-slate-300">{item.impact}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>

        {/* Quality Gates */}
        <section className="lg:col-span-7 border border-white/10 bg-[#12151B]">
          <div className="flex flex-wrap items-center justify-between gap-3 border-b border-white/10 px-5 py-4">
            <div>
              <h2 className="text-base font-semibold text-white">Phase 0 & Release Quality Gates</h2>
              <p className="mt-1 text-xs text-slate-400">
                Phase 1 gameplay remains locked until Unity 6 bootstrap passes.
              </p>
            </div>
            <div className="flex items-center gap-1 bg-[#0B0D10] p-1 border border-white/10">
              {(['All', 'Phase 0', 'Release'] as const).map((option) => (
                <button
                  key={option}
                  type="button"
                  onClick={() => setGateFilter(option)}
                  className={`px-3 py-1.5 text-xs font-medium transition-colors whitespace-nowrap shrink-0 cursor-pointer ${
                    gateFilter === option
                      ? 'bg-[#1F2530] text-white'
                      : 'text-slate-400 hover:text-white'
                  }`}
                >
                  {option}
                </button>
              ))}
            </div>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-white/10 text-xs text-slate-400">
                <tr>
                  <th className="px-5 py-3 font-medium">ID</th>
                  <th className="px-3 py-3 font-medium">Requirement</th>
                  <th className="px-3 py-3 font-medium">State</th>
                  <th className="px-5 py-3 font-medium">Evidence</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-white/5 text-xs">
                {filteredGates.map((gate) => (
                  <tr key={gate.id} className="hover:bg-white/[0.02]">
                    <td className="px-5 py-3 font-mono text-slate-400 whitespace-nowrap tabular-nums">
                      {gate.id}
                    </td>
                    <td className="px-3 py-3 font-medium text-slate-100">{gate.requirement}</td>
                    <td className="px-3 py-3 whitespace-nowrap">
                      {gate.status === 'Verified' && (
                        <span className="inline-flex items-center gap-1.5 text-emerald-400">
                          <CheckCircle2 className="h-3.5 w-3.5" aria-hidden="true" />
                          Verified
                        </span>
                      )}
                      {gate.status === 'Draft Ready' && (
                        <span className="inline-flex items-center gap-1.5 text-amber-400">
                          <Clock className="h-3.5 w-3.5" aria-hidden="true" />
                          Draft Ready
                        </span>
                      )}
                      {gate.status === 'Blocked' && (
                        <span className="inline-flex items-center gap-1.5 text-red-400">
                          <XCircle className="h-3.5 w-3.5" aria-hidden="true" />
                          Blocked
                        </span>
                      )}
                      {gate.status === 'Unverified' && (
                        <span className="inline-flex items-center gap-1.5 text-slate-400">
                          <AlertTriangle className="h-3.5 w-3.5" aria-hidden="true" />
                          Unverified
                        </span>
                      )}
                    </td>
                    <td className="px-5 py-3 text-slate-400">{gate.note}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      </div>
    </div>
  );
}
