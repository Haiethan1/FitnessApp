import { Link } from 'react-router-dom';
import type { Workout } from '../lib/api';

const categoryColors: Record<string, string> = {
  Cardio: 'bg-red-500',
  Strength: 'bg-blue-800',
  Racket: 'bg-green-500',
  Water: 'bg-blue-500',
  Winter: 'bg-gray-400',
  Flexibility: 'bg-purple-500',
  Team: 'bg-yellow-500',
  Other: 'bg-gray-500',
};

function formatDuration(seconds: number): string {
  const h = Math.floor(seconds / 3600);
  const m = Math.floor((seconds % 3600) / 60);
  const s = seconds % 60;
  if (h > 0) return `${h}h ${m}m`;
  return `${m}m ${s}s`;
}

function formatDistance(meters: number): string {
  const km = meters / 1000;
  return `${km.toFixed(2)} km`;
}

export default function WorkoutCard({ workout }: { workout: Workout }) {
  const date = new Date(workout.startDate);
  const color = categoryColors[workout.category] || 'bg-gray-500';

  return (
    <Link
      to={`/workouts/${workout.id}`}
      className="block rounded-lg border border-gray-700 bg-gray-800 p-4 hover:border-gray-500 transition-colors"
    >
      <div className="flex items-center justify-between mb-2">
        <div className="flex items-center gap-2">
          <span className={`inline-block w-3 h-3 rounded-full ${color}`} />
          <span className="font-semibold text-white">{workout.activityType}</span>
        </div>
        <span className="text-sm text-gray-400">
          {date.toLocaleDateString(undefined, { month: 'short', day: 'numeric', year: 'numeric' })}
        </span>
      </div>

      <div className="flex gap-4 text-sm text-gray-300">
        <span>{formatDuration(workout.durationSeconds)}</span>
        {workout.summary?.distanceMeters != null && workout.summary.distanceMeters > 0 && (
          <span>{formatDistance(workout.summary.distanceMeters)}</span>
        )}
        {workout.summary?.elevationGainMeters != null && workout.summary.elevationGainMeters > 0 && (
          <span>{workout.summary.elevationGainMeters.toFixed(0)} m elev</span>
        )}
        {workout.summary?.avgHeartRate != null && (
          <span>{workout.summary.avgHeartRate} bpm</span>
        )}
        {workout.caloriesBurned != null && workout.caloriesBurned > 0 && (
          <span>{workout.caloriesBurned} kcal</span>
        )}
      </div>

      {workout.notes && (
        <p className="mt-2 text-sm text-gray-500 truncate">{workout.notes}</p>
      )}
    </Link>
  );
}
