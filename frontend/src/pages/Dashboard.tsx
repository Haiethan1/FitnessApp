import { useEffect, useState } from 'react';
import { getWorkouts, syncStrava, type Workout } from '../lib/api';
import WorkoutCard from '../components/WorkoutCard';
import WeeklyChart from '../components/WeeklyChart';

const categories = ['All', 'Cardio', 'Strength', 'Racket', 'Water', 'Winter', 'Flexibility', 'Team', 'Other'];

export default function Dashboard() {
  const [workouts, setWorkouts] = useState<Workout[]>([]);
  const [category, setCategory] = useState('All');
  const [loading, setLoading] = useState(true);
  const [syncing, setSyncing] = useState(false);
  const [error, setError] = useState('');

  const fetchWorkouts = async () => {
    setLoading(true);
    setError('');
    try {
      const data = await getWorkouts(category === 'All' ? undefined : category);
      setWorkouts(data);
    } catch {
      setError('Failed to load workouts');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchWorkouts();
  }, [category]);

  const handleSync = async () => {
    setSyncing(true);
    try {
      const result = await syncStrava();
      alert(`Synced ${result.synced} workout(s) from Strava`);
      fetchWorkouts();
    } catch {
      alert('Sync failed — is your Strava account connected?');
    } finally {
      setSyncing(false);
    }
  };

  return (
    <div className="max-w-4xl mx-auto px-4 py-8">
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-2xl font-bold text-white">Dashboard</h1>
        <button
          onClick={handleSync}
          disabled={syncing}
          className="px-4 py-2 bg-orange-500 hover:bg-orange-600 disabled:opacity-50 text-white rounded-lg text-sm font-medium transition-colors"
        >
          {syncing ? 'Syncing...' : 'Sync Strava'}
        </button>
      </div>

      <WeeklyChart workouts={workouts} />

      <div className="mt-6">
        <div className="flex gap-2 flex-wrap mb-4">
          {categories.map(cat => (
            <button
              key={cat}
              onClick={() => setCategory(cat)}
              className={`px-3 py-1 rounded-full text-sm transition-colors ${
                category === cat
                  ? 'bg-blue-500 text-white'
                  : 'bg-gray-700 text-gray-300 hover:bg-gray-600'
              }`}
            >
              {cat}
            </button>
          ))}
        </div>

        {error && <p className="text-red-400 mb-4">{error}</p>}

        {loading ? (
          <p className="text-gray-400">Loading...</p>
        ) : workouts.length === 0 ? (
          <p className="text-gray-500">No workouts found. Sync from Strava or import a file.</p>
        ) : (
          <div className="space-y-3">
            {workouts.map(w => (
              <WorkoutCard key={w.id} workout={w} />
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
