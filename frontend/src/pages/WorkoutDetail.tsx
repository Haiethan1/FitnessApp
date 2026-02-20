import { useEffect, useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { getWorkout, type Workout } from '../lib/api';
import RouteMap from '../components/RouteMap';

function formatDuration(seconds: number): string {
  const h = Math.floor(seconds / 3600);
  const m = Math.floor((seconds % 3600) / 60);
  const s = seconds % 60;
  if (h > 0) return `${h}h ${m}m ${s}s`;
  return `${m}m ${s}s`;
}

function formatPace(secPerKm: number): string {
  const m = Math.floor(secPerKm / 60);
  const s = Math.round(secPerKm % 60);
  return `${m}:${s.toString().padStart(2, '0')} /km`;
}

export default function WorkoutDetail() {
  const { id } = useParams<{ id: string }>();
  const [workout, setWorkout] = useState<Workout | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!id) return;
    setLoading(true);
    getWorkout(id)
      .then(setWorkout)
      .catch(() => setError('Failed to load workout'))
      .finally(() => setLoading(false));
  }, [id]);

  if (loading) return <div className="max-w-4xl mx-auto px-4 py-8 text-gray-400">Loading...</div>;
  if (error || !workout) return <div className="max-w-4xl mx-auto px-4 py-8 text-red-400">{error || 'Not found'}</div>;

  const date = new Date(workout.startDate);
  const s = workout.summary;

  return (
    <div className="max-w-4xl mx-auto px-4 py-8">
      <Link to="/" className="text-blue-400 hover:text-blue-300 text-sm mb-4 inline-block">&larr; Back</Link>

      <div className="flex items-center gap-3 mb-6">
        <h1 className="text-2xl font-bold text-white">{workout.activityType}</h1>
        <span className="px-2 py-0.5 rounded text-xs bg-gray-700 text-gray-300">{workout.source}</span>
        <span className="px-2 py-0.5 rounded text-xs bg-gray-700 text-gray-300">{workout.category}</span>
      </div>

      <p className="text-gray-400 mb-6">
        {date.toLocaleDateString(undefined, { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' })}
        {' at '}
        {date.toLocaleTimeString(undefined, { hour: '2-digit', minute: '2-digit' })}
      </p>

      {/* Stats grid */}
      <div className="grid grid-cols-2 md:grid-cols-4 gap-4 mb-6">
        <StatBox label="Duration" value={formatDuration(workout.durationSeconds)} />
        {s?.distanceMeters != null && s.distanceMeters > 0 && (
          <StatBox label="Distance" value={`${(s.distanceMeters / 1000).toFixed(2)} km`} />
        )}
        {s?.elevationGainMeters != null && s.elevationGainMeters > 0 && (
          <StatBox label="Elevation" value={`${s.elevationGainMeters.toFixed(0)} m`} />
        )}
        {s?.avgPaceSecondsPerKm != null && (
          <StatBox label="Avg Pace" value={formatPace(s.avgPaceSecondsPerKm)} />
        )}
        {s?.avgHeartRate != null && (
          <StatBox label="Avg HR" value={`${s.avgHeartRate} bpm`} />
        )}
        {s?.maxHeartRate != null && (
          <StatBox label="Max HR" value={`${s.maxHeartRate} bpm`} />
        )}
        {s?.maxSpeedMetersPerSecond != null && (
          <StatBox label="Max Speed" value={`${(s.maxSpeedMetersPerSecond * 3.6).toFixed(1)} km/h`} />
        )}
        {workout.caloriesBurned != null && workout.caloriesBurned > 0 && (
          <StatBox label="Calories" value={`${workout.caloriesBurned} kcal`} />
        )}
      </div>

      {/* Map */}
      {workout.activityPoints && workout.activityPoints.length > 0 && (
        <div className="mb-6">
          <h2 className="text-lg font-semibold text-white mb-3">Route</h2>
          <RouteMap points={workout.activityPoints} />
        </div>
      )}

      {/* Notes */}
      {workout.notes && (
        <div className="rounded-lg border border-gray-700 bg-gray-800 p-4">
          <h2 className="text-sm font-medium text-gray-400 mb-2">Notes</h2>
          <p className="text-gray-300">{workout.notes}</p>
        </div>
      )}
    </div>
  );
}

function StatBox({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-lg border border-gray-700 bg-gray-800 p-3">
      <p className="text-xs text-gray-500 uppercase">{label}</p>
      <p className="text-lg font-semibold text-white">{value}</p>
    </div>
  );
}
