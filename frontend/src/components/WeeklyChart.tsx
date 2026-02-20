import { BarChart, Bar, XAxis, YAxis, Tooltip, ResponsiveContainer, CartesianGrid } from 'recharts';
import type { Workout } from '../lib/api';

interface DayData {
  day: string;
  distance: number;
}

function getWeeklyData(workouts: Workout[]): DayData[] {
  const now = new Date();
  const days: DayData[] = [];

  for (let i = 6; i >= 0; i--) {
    const d = new Date(now);
    d.setDate(d.getDate() - i);
    const key = d.toISOString().slice(0, 10);
    const label = d.toLocaleDateString(undefined, { weekday: 'short' });

    const dayWorkouts = workouts.filter(w => w.startDate.slice(0, 10) === key);
    const totalKm = dayWorkouts.reduce((sum, w) => {
      return sum + (w.summary?.distanceMeters ?? 0) / 1000;
    }, 0);

    days.push({ day: label, distance: Math.round(totalKm * 100) / 100 });
  }

  return days;
}

export default function WeeklyChart({ workouts }: { workouts: Workout[] }) {
  const data = getWeeklyData(workouts);
  const hasData = data.some(d => d.distance > 0);

  if (!hasData) {
    return (
      <div className="rounded-lg border border-gray-700 bg-gray-800 p-6 text-center text-gray-500">
        No distance data this week
      </div>
    );
  }

  return (
    <div className="rounded-lg border border-gray-700 bg-gray-800 p-4">
      <h3 className="text-sm font-medium text-gray-400 mb-3">Weekly Distance (km)</h3>
      <ResponsiveContainer width="100%" height={200}>
        <BarChart data={data}>
          <CartesianGrid strokeDasharray="3 3" stroke="#374151" />
          <XAxis dataKey="day" tick={{ fill: '#9ca3af', fontSize: 12 }} />
          <YAxis tick={{ fill: '#9ca3af', fontSize: 12 }} />
          <Tooltip
            contentStyle={{ backgroundColor: '#1f2937', border: '1px solid #374151', borderRadius: 8 }}
            labelStyle={{ color: '#e5e7eb' }}
            itemStyle={{ color: '#60a5fa' }}
          />
          <Bar dataKey="distance" fill="#3b82f6" radius={[4, 4, 0, 0]} />
        </BarChart>
      </ResponsiveContainer>
    </div>
  );
}
