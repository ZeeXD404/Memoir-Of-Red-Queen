import { useState } from 'react';
import { OverviewView } from './components/OverviewView';
import { ArchitectureView } from './components/ArchitectureView';
import { AssetsView } from './components/AssetsView';
import { PackagingView } from './components/PackagingView';
import { DocumentsView } from './components/DocumentsView';
import {
  ENVIRONMENT_CHECKS,
  INITIAL_ADDRESSABLES_CONFIG,
  INITIAL_ASSET_REGISTRY,
  QUALITY_GATES,
  RELEASE_CONFIG,
} from './data/projectSources';
import { validateAddressablesConfig } from './lib/addressablesValidator';
import { Download } from 'lucide-react';

type TabKey = 'overview' | 'architecture' | 'assets' | 'packaging' | 'documents';

const NAV_ITEMS: Array<{ key: TabKey; label: string }> = [
  { key: 'overview', label: 'Overview' },
  { key: 'architecture', label: 'Architecture' },
  { key: 'assets', label: 'Assets' },
  { key: 'packaging', label: 'Packaging' },
  { key: 'documents', label: 'Documents' },
];

export default function App() {
  const [activeTab, setActiveTab] = useState<TabKey>('overview');

  function handleExportAudit() {
    const payload = {
      project: RELEASE_CONFIG.projectName,
      generatedAtUtc: new Date().toISOString(),
      environmentNote: 'Node/React container — Unity 6 LTS Editor not installed.',
      environmentChecks: ENVIRONMENT_CHECKS,
      qualityGates: QUALITY_GATES,
      addressablesValidation: validateAddressablesConfig(INITIAL_ADDRESSABLES_CONFIG),
      assetRegistryCount: INITIAL_ASSET_REGISTRY.length,
    };
    const blob = new Blob([JSON.stringify(payload, null, 2)], { type: 'application/json' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'memoir-of-red-queen-phase0-audit.json';
    a.click();
    URL.revokeObjectURL(url);
  }

  return (
    <div className="min-h-screen bg-[#0B0D10] text-[#E6EAF0] flex flex-col">
      {/* Strict 3-zone Top Bar Contract */}
      <header className="sticky top-0 z-30 border-b border-white/10 bg-[#0B0D10]/95 backdrop-blur">
        <div className="mx-auto flex max-w-[1360px] items-center justify-between gap-8 px-4 py-3.5 md:px-8">
          {/* Zone 1: Single-element brand wordmark */}
          <a
            href="#top"
            onClick={(e) => {
              e.preventDefault();
              setActiveTab('overview');
            }}
            className="text-base font-semibold tracking-tight text-white whitespace-nowrap shrink-0"
          >
            Memoir of Red Queen
          </a>

          {/* Zone 2: 5 concise single-line nav buttons */}
          <nav aria-label="Primary sections" className="hidden md:flex items-center gap-6">
            {NAV_ITEMS.map((item) => {
              const active = activeTab === item.key;
              return (
                <button
                  key={item.key}
                  type="button"
                  onClick={() => setActiveTab(item.key)}
                  aria-current={active ? 'page' : undefined}
                  className={`py-1 text-sm font-medium transition-colors whitespace-nowrap shrink-0 cursor-pointer border-b ${
                    active
                      ? 'border-[#DC2626] text-white'
                      : 'border-transparent text-slate-400 hover:text-white'
                  }`}
                >
                  {item.label}
                </button>
              );
            })}
          </nav>

          {/* Zone 3: 1 primary action */}
          <button
            type="button"
            onClick={handleExportAudit}
            className="inline-flex items-center gap-2 border border-white/15 bg-[#161A22] px-3.5 py-2 text-xs font-medium text-white transition-colors hover:bg-[#1F2530] whitespace-nowrap shrink-0 cursor-pointer"
          >
            <Download className="h-3.5 w-3.5" aria-hidden="true" />
            Export Audit
          </button>
        </div>

        {/* Mobile navigation row */}
        <nav
          aria-label="Mobile sections"
          className="flex md:hidden items-center gap-4 overflow-x-auto border-t border-white/5 px-4 py-2"
        >
          {NAV_ITEMS.map((item) => {
            const active = activeTab === item.key;
            return (
              <button
                key={item.key}
                type="button"
                onClick={() => setActiveTab(item.key)}
                className={`py-1 text-xs font-medium whitespace-nowrap shrink-0 cursor-pointer border-b ${
                  active ? 'border-[#DC2626] text-white' : 'border-transparent text-slate-400'
                }`}
              >
                {item.label}
              </button>
            );
          })}
        </nav>
      </header>

      <main id="top" className="mx-auto w-full max-w-[1360px] flex-1 px-4 py-8 md:px-8 md:py-10">
        {activeTab === 'overview' && <OverviewView onNavigate={setActiveTab} />}
        {activeTab === 'architecture' && <ArchitectureView />}
        {activeTab === 'assets' && <AssetsView />}
        {activeTab === 'packaging' && <PackagingView />}
        {activeTab === 'documents' && <DocumentsView />}
      </main>

      <footer className="border-t border-white/10 py-6">
        <div className="mx-auto flex max-w-[1360px] flex-wrap items-center justify-between gap-4 px-4 text-xs text-slate-400 md:px-8">
          <span>Memoir of Red Queen · Phase 0 Architecture & Release Packaging Blueprint</span>
          <span>Target: Unity 6 LTS · Windows PC (x64) & Android (ARM64 APK)</span>
        </div>
      </footer>
    </div>
  );
}
