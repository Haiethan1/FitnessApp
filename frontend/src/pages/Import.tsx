import { useState } from 'react';
import { importFile } from '../lib/api';
import { useUser } from '../App';

type ImportType = 'apple-health' | 'gpx' | 'csv';

const importTypes: { type: ImportType; label: string; accept: string; description: string }[] = [
  { type: 'apple-health', label: 'Apple Health', accept: '.xml,.zip', description: 'Upload your Apple Health export.xml file (up to 200 MB)' },
  { type: 'gpx', label: 'GPX', accept: '.gpx', description: 'Upload a GPX track file (up to 50 MB)' },
  { type: 'csv', label: 'CSV', accept: '.csv', description: 'Upload a CSV file with workout data (up to 10 MB)' },
];

export default function Import() {
  const { user, loading } = useUser();

  if (loading) {
    return <div className="max-w-4xl mx-auto px-4 py-8 text-gray-400">Loading...</div>;
  }

  if (!user) {
    return (
      <div className="max-w-4xl mx-auto px-4 py-8">
        <div className="rounded-lg border border-yellow-600 bg-yellow-900/20 p-5">
          <h2 className="text-lg font-semibold text-yellow-400 mb-2">Connect Strava first</h2>
          <p className="text-sm text-gray-300 mb-4">You need to connect a Strava account before importing workouts.</p>
          <a href="/settings" className="inline-block px-4 py-2 bg-orange-500 hover:bg-orange-600 text-white rounded-lg text-sm font-medium transition-colors">
            Go to Settings
          </a>
        </div>
      </div>
    );
  }

  return (
    <div className="max-w-4xl mx-auto px-4 py-8">
      <h1 className="text-2xl font-bold text-white mb-6">Import Workouts</h1>
      <div className="space-y-6">
        {importTypes.map(t => (
          <ImportCard key={t.type} userId={user.id} {...t} />
        ))}
      </div>
    </div>
  );
}

function ImportCard({ type, label, accept, description, userId }: { type: ImportType; label: string; accept: string; description: string; userId: string }) {
  const [file, setFile] = useState<File | null>(null);
  const [uploading, setUploading] = useState(false);
  const [result, setResult] = useState<{ success: boolean; message: string } | null>(null);

  const handleSubmit = async () => {
    if (!file) return;
    setUploading(true);
    setResult(null);
    try {
      await importFile(type, file, userId);
      setResult({ success: true, message: 'Import queued successfully. Workouts will appear shortly.' });
      setFile(null);
    } catch {
      setResult({ success: false, message: 'Import failed. Check the file format and try again.' });
    } finally {
      setUploading(false);
    }
  };

  return (
    <div className="rounded-lg border border-gray-700 bg-gray-800 p-5">
      <h2 className="text-lg font-semibold text-white mb-1">{label}</h2>
      <p className="text-sm text-gray-400 mb-4">{description}</p>

      <div className="flex items-center gap-3">
        <label className="flex-1">
          <input
            type="file"
            accept={accept}
            onChange={e => { setFile(e.target.files?.[0] ?? null); setResult(null); }}
            className="block w-full text-sm text-gray-400 file:mr-4 file:py-2 file:px-4 file:rounded-lg file:border-0 file:text-sm file:font-medium file:bg-gray-700 file:text-white hover:file:bg-gray-600 file:cursor-pointer"
          />
        </label>
        <button
          onClick={handleSubmit}
          disabled={!file || uploading}
          className="px-4 py-2 bg-blue-500 hover:bg-blue-600 disabled:opacity-50 text-white rounded-lg text-sm font-medium transition-colors whitespace-nowrap"
        >
          {uploading ? 'Uploading...' : 'Upload'}
        </button>
      </div>

      {result && (
        <p className={`mt-3 text-sm ${result.success ? 'text-green-400' : 'text-red-400'}`}>
          {result.message}
        </p>
      )}
    </div>
  );
}
