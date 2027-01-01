import { useMemo, useState } from 'react';
import { INITIAL_ASSET_REGISTRY, type AssetRegistryEntry } from '../data/projectSources';
import { ExternalLink, Plus, Download, Search, X } from 'lucide-react';

const STORAGE_KEY = 'morq_asset_registry_custom_v1';

function loadCustomEntries(): AssetRegistryEntry[] {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as AssetRegistryEntry[]) : [];
  } catch {
    return [];
  }
}

export function AssetsView() {
  const [customEntries, setCustomEntries] = useState<AssetRegistryEntry[]>(() => loadCustomEntries());
  const [search, setSearch] = useState('');
  const [sourceFilter, setSourceFilter] = useState('All');
  const [showAdd, setShowAdd] = useState(false);

  const [formName, setFormName] = useState('');
  const [formCategory, setFormCategory] = useState('Peralatan Laboratorium');
  const [formSource, setFormSource] = useState('Poly Haven');
  const [formUrl, setFormUrl] = useState('');
  const [formLicense, setFormLicense] = useState('CC0 1.0');
  const [formFormat, setFormFormat] = useState('glTF / FBX');
  const [formError, setFormError] = useState('');

  const allEntries = useMemo(() => [...INITIAL_ASSET_REGISTRY, ...customEntries], [customEntries]);
  const sources = useMemo(
    () => ['All', ...Array.from(new Set(allEntries.map((e) => e.source)))],
    [allEntries]
  );

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    return allEntries.filter((entry) => {
      if (sourceFilter !== 'All' && entry.source !== sourceFilter) return false;
      if (!q) return true;
      return (
        entry.id.toLowerCase().includes(q) ||
        entry.name.toLowerCase().includes(q) ||
        entry.category.toLowerCase().includes(q) ||
        entry.license.toLowerCase().includes(q)
      );
    });
  }, [allEntries, search, sourceFilter]);

  function handleAdd(e: React.FormEvent) {
    e.preventDefault();
    setFormError('');
    if (!formName.trim()) {
      setFormError('Asset name is required.');
      return;
    }
    try {
      const parsed = new URL(formUrl.trim());
      if (parsed.protocol !== 'https:' && parsed.protocol !== 'http:') {
        setFormError('URL must start with https:// or http://.');
        return;
      }
    } catch {
      setFormError('Enter a valid verified source URL.');
      return;
    }

    const newEntry: AssetRegistryEntry = {
      id: `USR-${String(customEntries.length + 1).padStart(3, '0')}`,
      name: formName.trim(),
      category: formCategory.trim() || 'Props',
      source: formSource.trim() || 'External',
      url: formUrl.trim(),
      license: formLicense.trim() || 'Verify license',
      format: formFormat.trim() || 'FBX / glTF',
      size: 'TBD',
      unityCompat: 'Needs Verification',
      downloadStatus: 'Not Downloaded',
      importStatus: 'Not Imported',
      integrationStatus: 'Pending',
    };

    const next = [...customEntries, newEntry];
    setCustomEntries(next);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
    setFormName('');
    setFormUrl('');
    setShowAdd(false);
  }

  function handleExportMarkdown() {
    const header = [
      '| Asset ID | Nama | Kategori | Sumber | URL Asli | Lisensi | Format | Ukuran | Unity Compatibility | Status Download | Status Import | Status Integrasi |',
      '| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |',
    ];
    const rows = allEntries.map(
      (e) =>
        `| \`${e.id}\` | ${e.name} | ${e.category} | ${e.source} | ${e.url} | ${e.license} | ${e.format} | ${e.size} | ${e.unityCompat} | ${e.downloadStatus} | ${e.importStatus} | ${e.integrationStatus} |`
    );
    const blob = new Blob([[...header, ...rows].join('\n')], { type: 'text/markdown;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'ASSET_REGISTRY_EXPORT.md';
    a.click();
    URL.revokeObjectURL(url);
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-4 border-b border-white/10 pb-5">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight text-white">Verified Asset Registry</h1>
          <p className="mt-1.5 max-w-2xl text-sm text-slate-400">
            12-field registry pointing exclusively to verified official repositories. Zero fake file
            URLs; zero assets claimed downloaded or integrated before physical Unity import.
          </p>
        </div>
        <div className="flex items-center gap-2">
          <button
            type="button"
            onClick={handleExportMarkdown}
            className="inline-flex items-center gap-2 border border-white/15 bg-[#12151B] px-3.5 py-2 text-xs font-medium text-slate-100 transition-colors hover:bg-[#1B2029] whitespace-nowrap shrink-0 cursor-pointer"
          >
            <Download className="h-3.5 w-3.5" aria-hidden="true" />
            Export Markdown
          </button>
          <button
            type="button"
            onClick={() => setShowAdd((v) => !v)}
            className="inline-flex items-center gap-2 bg-[#B91C1C] px-3.5 py-2 text-xs font-medium text-white transition-colors hover:bg-[#991B1B] whitespace-nowrap shrink-0 cursor-pointer"
          >
            {showAdd ? <X className="h-3.5 w-3.5" aria-hidden="true" /> : <Plus className="h-3.5 w-3.5" aria-hidden="true" />}
            {showAdd ? 'Close Form' : 'Add Registry Entry'}
          </button>
        </div>
      </div>

      {showAdd && (
        <form onSubmit={handleAdd} className="border border-white/15 bg-[#12151B] p-5 space-y-4">
          <div className="text-sm font-semibold text-white">Log New External Asset Candidate</div>
          <div className="grid grid-cols-1 gap-4 md:grid-cols-3">
            <label className="block text-xs text-slate-300">
              Asset Name
              <input
                type="text"
                value={formName}
                onChange={(e) => setFormName(e.target.value)}
                placeholder="e.g. Surgical Monitor Low-Poly"
                className="mt-1.5 w-full border border-white/15 bg-[#0B0D10] px-3 py-2 text-sm text-white placeholder:text-slate-500 focus:border-red-500 focus:outline-none"
              />
            </label>
            <label className="block text-xs text-slate-300">
              Category
              <input
                type="text"
                value={formCategory}
                onChange={(e) => setFormCategory(e.target.value)}
                className="mt-1.5 w-full border border-white/15 bg-[#0B0D10] px-3 py-2 text-sm text-white focus:border-red-500 focus:outline-none"
              />
            </label>
            <label className="block text-xs text-slate-300">
              Source Platform
              <input
                type="text"
                value={formSource}
                onChange={(e) => setFormSource(e.target.value)}
                className="mt-1.5 w-full border border-white/15 bg-[#0B0D10] px-3 py-2 text-sm text-white focus:border-red-500 focus:outline-none"
              />
            </label>
            <label className="block text-xs text-slate-300 md:col-span-2">
              Verified Source URL
              <input
                type="url"
                value={formUrl}
                onChange={(e) => setFormUrl(e.target.value)}
                placeholder="https://polyhaven.com/..."
                className="mt-1.5 w-full border border-white/15 bg-[#0B0D10] px-3 py-2 text-sm text-white placeholder:text-slate-500 focus:border-red-500 focus:outline-none"
              />
            </label>
            <label className="block text-xs text-slate-300">
              License
              <input
                type="text"
                value={formLicense}
                onChange={(e) => setFormLicense(e.target.value)}
                className="mt-1.5 w-full border border-white/15 bg-[#0B0D10] px-3 py-2 text-sm text-white focus:border-red-500 focus:outline-none"
              />
            </label>
          </div>
          {formError && <p className="text-xs text-red-400">{formError}</p>}
          <div className="flex justify-end gap-2">
            <button
              type="button"
              onClick={() => setShowAdd(false)}
              className="border border-white/15 px-4 py-2 text-xs font-medium text-slate-300 hover:text-white cursor-pointer"
            >
              Cancel
            </button>
            <button
              type="submit"
              className="bg-[#B91C1C] px-4 py-2 text-xs font-medium text-white hover:bg-[#991B1B] cursor-pointer"
            >
              Save to Registry
            </button>
          </div>
        </form>
      )}

      {/* Search & filter */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div className="relative flex-1 min-w-[240px] max-w-md">
          <Search className="pointer-events-none absolute left-3 top-2.5 h-4 w-4 text-slate-400" aria-hidden="true" />
          <input
            type="search"
            aria-label="Search asset registry"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Filter by ID, name, category, or license..."
            className="w-full border border-white/10 bg-[#12151B] py-2 pl-9 pr-3 text-sm text-white placeholder:text-slate-500 focus:border-red-500 focus:outline-none"
          />
        </div>
        <div className="flex flex-wrap items-center gap-1 border border-white/10 bg-[#12151B] p-1">
          {sources.map((src) => (
            <button
              key={src}
              type="button"
              onClick={() => setSourceFilter(src)}
              className={`px-2.5 py-1.5 text-xs font-medium transition-colors whitespace-nowrap shrink-0 cursor-pointer ${
                sourceFilter === src ? 'bg-[#222834] text-white' : 'text-slate-400 hover:text-white'
              }`}
            >
              {src}
            </button>
          ))}
        </div>
      </div>

      {/* Table */}
      <div className="overflow-x-auto border border-white/10 bg-[#12151B]">
        <table className="w-full text-left text-xs">
          <thead className="border-b border-white/10 text-slate-400">
            <tr>
              <th className="px-4 py-3 font-medium">ID</th>
              <th className="px-4 py-3 font-medium">Asset & Category</th>
              <th className="px-4 py-3 font-medium">Source & URL</th>
              <th className="px-4 py-3 font-medium">License</th>
              <th className="px-4 py-3 font-medium">Format / Budget</th>
              <th className="px-4 py-3 font-medium">Unity Status</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-white/5">
            {filtered.map((item) => (
              <tr key={item.id} className="hover:bg-white/[0.02]">
                <td className="px-4 py-3 font-mono text-slate-400 whitespace-nowrap tabular-nums">
                  {item.id}
                </td>
                <td className="px-4 py-3">
                  <div className="font-medium text-slate-100">{item.name}</div>
                  <div className="mt-0.5 text-slate-400">{item.category}</div>
                </td>
                <td className="px-4 py-3">
                  <a
                    href={item.url}
                    target="_blank"
                    rel="noopener noreferrer"
                    className="inline-flex items-center gap-1.5 text-slate-200 underline decoration-white/25 underline-offset-2 hover:text-white hover:decoration-red-400"
                  >
                    {item.source}
                    <ExternalLink className="h-3 w-3 shrink-0" aria-hidden="true" />
                  </a>
                </td>
                <td className="px-4 py-3 text-slate-300">{item.license}</td>
                <td className="px-4 py-3 text-slate-300">
                  <div>{item.format}</div>
                  <div className="mt-0.5 text-slate-400">{item.size}</div>
                </td>
                <td className="px-4 py-3 whitespace-nowrap text-slate-300">
                  <div>{item.downloadStatus} · {item.importStatus}</div>
                  <div className="mt-0.5 text-slate-400">{item.integrationStatus} · {item.unityCompat}</div>
                </td>
              </tr>
            ))}
            {filtered.length === 0 && (
              <tr>
                <td colSpan={6} className="px-4 py-10 text-center text-sm text-slate-400">
                  No matching assets found. Clear filters or add a new verified source entry.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      <p className="text-xs text-slate-400">
        Roblox character evaluation note: <span className="font-mono">.rbxm</span> / <span className="font-mono">.rbxmx</span> files are not Unity-native and require Blender export (<span className="font-mono">FBX/glTF</span>). Realistic humanoid assets remain the recommended path for Jee Miko and Sintya.
      </p>
    </div>
  );
}
