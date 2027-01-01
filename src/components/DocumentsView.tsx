import { useMemo, useState } from 'react';
import { PROJECT_ARTIFACTS, type ProjectArtifact } from '../data/projectSources';
import { Copy, Check, Download, Search } from 'lucide-react';

const GROUPS: Array<'All' | ProjectArtifact['group']> = [
  'All',
  'Phase 0 Docs',
  'Packaging & CI Docs',
  'GitHub Workflows',
  'C# Scripts',
  'JSON Configs',
];

export function DocumentsView() {
  const [groupFilter, setGroupFilter] = useState<'All' | ProjectArtifact['group']>('All');
  const [search, setSearch] = useState('');
  const [activeId, setActiveId] = useState<string>(PROJECT_ARTIFACTS[0].id);
  const [copied, setCopied] = useState(false);

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    return PROJECT_ARTIFACTS.filter((doc) => {
      if (groupFilter !== 'All' && doc.group !== groupFilter) return false;
      if (!q) return true;
      return (
        doc.title.toLowerCase().includes(q) ||
        doc.path.toLowerCase().includes(q) ||
        doc.content.toLowerCase().includes(q)
      );
    });
  }, [groupFilter, search]);

  const activeDoc =
    filtered.find((d) => d.id === activeId) ??
    filtered[0] ??
    PROJECT_ARTIFACTS.find((d) => d.id === activeId) ??
    PROJECT_ARTIFACTS[0];

  async function handleCopy() {
    try {
      await navigator.clipboard.writeText(activeDoc.content);
      setCopied(true);
      setTimeout(() => setCopied(false), 1800);
    } catch {
      setCopied(false);
    }
  }

  function handleDownload() {
    const blob = new Blob([activeDoc.content], { type: 'text/plain;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = activeDoc.path.split('/').pop() ?? 'artifact.txt';
    a.click();
    URL.revokeObjectURL(url);
  }

  return (
    <div className="space-y-6">
      <div className="border-b border-white/10 pb-5">
        <h1 className="text-2xl font-semibold tracking-tight text-white">
          Documents, Workflows & Source Blueprint
        </h1>
        <p className="mt-1.5 text-sm text-slate-400">
          Live raw imports directly from workspace files — 13 Markdown reports, 3 GitHub Actions
          workflows, 6 C# scripts, and 4 JSON configuration manifests.
        </p>
      </div>

      {/* Filters */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div className="relative flex-1 min-w-[220px] max-w-sm">
          <Search className="pointer-events-none absolute left-3 top-2.5 h-4 w-4 text-slate-400" aria-hidden="true" />
          <input
            type="search"
            aria-label="Search documents and scripts"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Search text inside files..."
            className="w-full border border-white/10 bg-[#12151B] py-2 pl-9 pr-3 text-sm text-white placeholder:text-slate-500 focus:border-red-500 focus:outline-none"
          />
        </div>
        <div className="flex flex-wrap items-center gap-1 border border-white/10 bg-[#12151B] p-1">
          {GROUPS.map((g) => (
            <button
              key={g}
              type="button"
              onClick={() => setGroupFilter(g)}
              className={`px-2.5 py-1.5 text-xs font-medium transition-colors whitespace-nowrap shrink-0 cursor-pointer ${
                groupFilter === g ? 'bg-[#222834] text-white' : 'text-slate-400 hover:text-white'
              }`}
            >
              {g}
            </button>
          ))}
        </div>
      </div>

      {/* Two-pane reader */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        <aside className="lg:col-span-4 border border-white/10 bg-[#12151B] max-h-[680px] overflow-y-auto divide-y divide-white/5">
          {filtered.map((doc) => {
            const isSelected = doc.id === activeDoc.id;
            return (
              <button
                key={doc.id}
                type="button"
                onClick={() => setActiveId(doc.id)}
                className={`block w-full px-4 py-3 text-left transition-colors cursor-pointer ${
                  isSelected
                    ? 'bg-[#1D222D] text-white'
                    : 'text-slate-300 hover:bg-white/[0.03]'
                }`}
              >
                <div className="text-sm font-medium">{doc.title}</div>
                <div className="mt-0.5 truncate font-mono text-[11px] text-slate-400">
                  {doc.path}
                </div>
              </button>
            );
          })}
          {filtered.length === 0 && (
            <div className="p-6 text-center text-xs text-slate-400">
              No files match your search.
            </div>
          )}
        </aside>

        <section className="lg:col-span-8 border border-white/10 bg-[#12151B] flex flex-col min-w-0">
          <div className="flex flex-wrap items-center justify-between gap-3 border-b border-white/10 px-5 py-3.5">
            <div className="min-w-0">
              <div className="text-sm font-semibold text-white">{activeDoc.title}</div>
              <div className="truncate font-mono text-xs text-slate-400">{activeDoc.path}</div>
            </div>
            <div className="flex items-center gap-2 shrink-0">
              <button
                type="button"
                onClick={handleCopy}
                className="inline-flex items-center gap-1.5 border border-white/15 bg-[#0B0D10] px-3 py-1.5 text-xs font-medium text-slate-200 hover:border-white/30 whitespace-nowrap shrink-0 cursor-pointer"
              >
                {copied ? <Check className="h-3.5 w-3.5 text-emerald-400" aria-hidden="true" /> : <Copy className="h-3.5 w-3.5" aria-hidden="true" />}
                {copied ? 'Copied' : 'Copy'}
              </button>
              <button
                type="button"
                onClick={handleDownload}
                className="inline-flex items-center gap-1.5 border border-white/15 bg-[#0B0D10] px-3 py-1.5 text-xs font-medium text-slate-200 hover:border-white/30 whitespace-nowrap shrink-0 cursor-pointer"
              >
                <Download className="h-3.5 w-3.5" aria-hidden="true" />
                Download
              </button>
            </div>
          </div>
          <pre className="max-h-[615px] overflow-auto bg-[#0E1116] p-5 font-mono text-xs leading-relaxed text-slate-200 whitespace-pre-wrap break-words">
            {activeDoc.content}
          </pre>
        </section>
      </div>
    </div>
  );
}
