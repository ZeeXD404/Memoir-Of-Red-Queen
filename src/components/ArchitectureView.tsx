import { PROJECT_TREE, URP_PROFILES, type TreeNode } from '../data/projectSources';
import { Folder, FileCode2 } from 'lucide-react';

const SINTYA_STATES = [
  'Dormant',
  'Resting',
  'Awakening',
  'Wandering',
  'Investigating',
  'Following',
  'Aggressive',
  'Pursuing',
  'Attacking',
  'Stabilized',
];

const LAB_ZONES = [
  'Main Research Hall',
  'Experimentation Chamber',
  'Material Storage',
  'Medical Bay',
  'Control Room',
  'Server / Computer Room',
  'Observation Room',
  'Basement',
  'Sintya Containment Suite',
];

function TreeRows({ nodes, depth = 0 }: { nodes: TreeNode[]; depth?: number }) {
  return (
    <>
      {nodes.map((node) => (
        <div key={`${depth}-${node.name}`}>
          <div
            className="flex items-start justify-between gap-4 border-b border-white/5 py-2.5 pr-5 hover:bg-white/[0.02]"
            style={{ paddingLeft: `${20 + depth * 18}px` }}
          >
            <div className="flex items-center gap-2 min-w-0">
              {node.type === 'dir' ? (
                <Folder className="h-3.5 w-3.5 shrink-0 text-slate-400" aria-hidden="true" />
              ) : (
                <FileCode2 className="h-3.5 w-3.5 shrink-0 text-red-400" aria-hidden="true" />
              )}
              <span className="truncate font-mono text-xs text-slate-100">{node.name}</span>
            </div>
            {node.note && (
              <span className="max-w-[200px] truncate text-right text-xs text-slate-400 hidden sm:inline" title={node.note}>
                {node.note}
              </span>
            )}
          </div>
          {node.children && <TreeRows nodes={node.children} depth={depth + 1} />}
        </div>
      ))}
    </>
  );
}

export function ArchitectureView() {
  return (
    <div className="space-y-8">
      <div className="border-b border-white/10 pb-5">
        <h1 className="text-2xl font-semibold tracking-tight text-white">
          System Architecture & URP Profiles
        </h1>
        <p className="mt-1.5 max-w-3xl text-sm text-slate-400">
          Modular Unity 6 LTS blueprint shared by Windows PC and Android without duplicate gameplay
          code. Zero Phase 1 gameplay scripts have been implemented yet.
        </p>
      </div>

      {/* Modular dependency diagram + Folder scaffold */}
      <div className="grid grid-cols-1 gap-8 lg:grid-cols-12">
        <section className="lg:col-span-6 border border-white/10 bg-[#12151B]">
          <div className="border-b border-white/10 px-5 py-4">
            <h2 className="text-base font-semibold text-white">Scaffold Directory Tree</h2>
            <p className="mt-1 text-xs text-slate-400">
              Created on disk ready for Unity 6 LTS import (no .meta generated yet)
            </p>
          </div>
          <div className="max-h-[460px] overflow-y-auto">
            <TreeRows nodes={PROJECT_TREE} />
          </div>
        </section>

        <section className="lg:col-span-6 border border-white/10 bg-[#12151B] flex flex-col">
          <div className="border-b border-white/10 px-5 py-4">
            <h2 className="text-base font-semibold text-white">Module Dependency Map</h2>
            <p className="mt-1 text-xs text-slate-400">
              Strict decoupling via interfaces and domain event channels
            </p>
          </div>
          <div className="p-5 flex-1 flex flex-col justify-between gap-6">
            <svg
              viewBox="0 0 560 270"
              className="w-full h-auto"
              role="img"
              aria-label="Modular dependency architecture diagram"
            >
              <defs>
                <marker id="arrow" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="6" markerHeight="6" orient="auto-start-reverse">
                  <path d="M 0 0 L 10 5 L 0 10 z" fill="#64748B" />
                </marker>
              </defs>

              {/* Layer boxes */}
              <rect x="20" y="14" width="520" height="44" fill="#181D26" stroke="#334155" strokeWidth="1" />
              <text x="280" y="34" textAnchor="middle" fill="#E6EAF0" fontSize="12" fontWeight="600">UI Layer · PC Input & Android Touch</text>
              <text x="280" y="49" textAnchor="middle" fill="#94A3B8" fontSize="10">MainMenu · HUD · Inventory · Research · Content Manager Panel</text>

              <rect x="20" y="84" width="248" height="58" fill="#181D26" stroke="#334155" strokeWidth="1" />
              <text x="144" y="108" textAnchor="middle" fill="#E6EAF0" fontSize="12" fontWeight="600">Gameplay Modules</text>
              <text x="144" y="125" textAnchor="middle" fill="#94A3B8" fontSize="10">Player · Interaction · Inventory · Research</text>

              <rect x="292" y="84" width="248" height="58" fill="#181D26" stroke="#334155" strokeWidth="1" />
              <text x="416" y="108" textAnchor="middle" fill="#E6EAF0" fontSize="12" fontWeight="600">AI & Horror Director</text>
              <text x="416" y="125" textAnchor="middle" fill="#94A3B8" fontSize="10">Sintya 10-State FSM · Perception · Anomaly</text>

              <rect x="110" y="168" width="340" height="40" fill="#231215" stroke="#B91C1C" strokeWidth="1" />
              <text x="280" y="192" textAnchor="middle" fill="#FECACA" fontSize="12" fontWeight="600">Systems/Core · Interfaces & Event Channels</text>

              <rect x="20" y="226" width="520" height="34" fill="#141820" stroke="#334155" strokeWidth="1" />
              <text x="280" y="247" textAnchor="middle" fill="#CBD5E1" fontSize="11">Infrastructure: Save (Atomic JSON) · Audio Mixer · Dialogue · ContentDelivery (SHA-256)</text>

              {/* Connectors */}
              <line x1="144" y1="58" x2="144" y2="82" stroke="#64748B" strokeWidth="1.2" markerEnd="url(#arrow)" />
              <line x1="416" y1="58" x2="416" y2="82" stroke="#64748B" strokeWidth="1.2" markerEnd="url(#arrow)" />
              <line x1="144" y1="142" x2="210" y2="167" stroke="#64748B" strokeWidth="1.2" markerEnd="url(#arrow)" />
              <line x1="416" y1="142" x2="350" y2="167" stroke="#64748B" strokeWidth="1.2" markerEnd="url(#arrow)" />
              <line x1="280" y1="226" x2="280" y2="210" stroke="#64748B" strokeWidth="1.2" markerEnd="url(#arrow)" />
            </svg>

            <div className="border-t border-white/10 pt-4">
              <p className="text-xs font-medium text-slate-300">Sintya AI — 10 Required FSM States</p>
              <p className="mt-2 font-mono text-[11px] leading-relaxed text-slate-400">
                {SINTYA_STATES.join(' → ')}
              </p>
            </div>
            <div className="border-t border-white/10 pt-4">
              <p className="text-xs font-medium text-slate-300">Laboratory Complex — 9 Functional Zones</p>
              <p className="mt-2 text-xs leading-relaxed text-slate-400">
                {LAB_ZONES.join(' · ')}
              </p>
            </div>
          </div>
        </section>
      </div>

      {/* URP Platform Comparison Table */}
      <section className="border border-white/10 bg-[#12151B]">
        <div className="border-b border-white/10 px-5 py-4">
          <h2 className="text-base font-semibold text-white">URP Balanced Quality Profiles</h2>
          <p className="mt-1 text-xs text-slate-400">
            Loaded live from <span className="font-mono text-slate-300">ContentDelivery/ReleaseConfig/urp-platform-profiles.json</span>
          </p>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs">
            <thead className="border-b border-white/10 text-slate-400">
              <tr>
                <th className="px-5 py-3 font-medium">Parameter</th>
                {URP_PROFILES.map((p) => (
                  <th key={p.id} className="px-5 py-3 font-medium text-slate-200">
                    <div>{p.id}</div>
                    <div className="mt-0.5 font-normal text-slate-400">{p.platform}</div>
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-white/5 text-slate-300 tabular-nums">
              <tr>
                <td className="px-5 py-2.5 text-slate-400">Render Scale</td>
                {URP_PROFILES.map((p) => <td key={p.id} className="px-5 py-2.5 font-mono">{p.renderScale}</td>)}
              </tr>
              <tr>
                <td className="px-5 py-2.5 text-slate-400">Anti-Aliasing</td>
                {URP_PROFILES.map((p) => <td key={p.id} className="px-5 py-2.5">{p.antiAliasing}</td>)}
              </tr>
              <tr>
                <td className="px-5 py-2.5 text-slate-400">HDR</td>
                {URP_PROFILES.map((p) => <td key={p.id} className="px-5 py-2.5">{p.hdr ? 'Enabled' : 'Disabled'}</td>)}
              </tr>
              <tr>
                <td className="px-5 py-2.5 text-slate-400">Shadow Resolution / Distance</td>
                {URP_PROFILES.map((p) => (
                  <td key={p.id} className="px-5 py-2.5 font-mono">
                    {p.shadowResolution}px · {p.shadowDistanceMeters}m · {p.shadowCascades} cascade
                  </td>
                ))}
              </tr>
              <tr>
                <td className="px-5 py-2.5 text-slate-400">Additional Lights / Obj</td>
                {URP_PROFILES.map((p) => <td key={p.id} className="px-5 py-2.5 font-mono">{p.maxAdditionalLightsPerObject}</td>)}
              </tr>
              <tr>
                <td className="px-5 py-2.5 text-slate-400">SSAO</td>
                {URP_PROFILES.map((p) => <td key={p.id} className="px-5 py-2.5">{p.ssao}</td>)}
              </tr>
              <tr>
                <td className="px-5 py-2.5 text-slate-400">Texture Compression</td>
                {URP_PROFILES.map((p) => <td key={p.id} className="px-5 py-2.5 font-mono">{p.textureCompression}</td>)}
              </tr>
              <tr>
                <td className="px-5 py-2.5 text-slate-400">Graphics API</td>
                {URP_PROFILES.map((p) => <td key={p.id} className="px-5 py-2.5">{p.graphicsApis}</td>)}
              </tr>
              <tr>
                <td className="px-5 py-2.5 text-slate-400">Target Frame Rate</td>
                {URP_PROFILES.map((p) => <td key={p.id} className="px-5 py-2.5">{p.targetFps}</td>)}
              </tr>
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
