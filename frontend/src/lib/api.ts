import axios from 'axios';

const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL || '/api',
});

// --- Types ---

export interface Workout {
  id: string;
  userId: string;
  source: string;
  category: string;
  activityType: string;
  startDate: string;
  durationSeconds: number;
  caloriesBurned: number | null;
  notes: string | null;
  externalId: string | null;
  createdAt: string;
  summary: WorkoutSummary | null;
  activityPoints?: ActivityPoint[];
  heartRatePoints?: HeartRatePoint[];
}

export interface WorkoutSummary {
  id: string;
  distanceMeters: number | null;
  elevationGainMeters: number | null;
  avgHeartRate: number | null;
  maxHeartRate: number | null;
  avgPaceSecondsPerKm: number | null;
  maxSpeedMetersPerSecond: number | null;
}

export interface ActivityPoint {
  id: string;
  latitude: number;
  longitude: number;
  altitudeMeters: number | null;
  timestamp: string;
}

export interface HeartRatePoint {
  id: string;
  beatsPerMinute: number;
  timestamp: string;
}

export interface ImportResult {
  workoutsCreated: number;
  errors: string[];
}

export interface ChannelMapping {
  id: string;
  guildId: string;
  channelId: string;
  createdAt: string;
}

// --- API calls ---

export async function getWorkouts(category?: string, page = 1, pageSize = 20): Promise<Workout[]> {
  const params: Record<string, string | number> = { page, pageSize };
  if (category) params.category = category;
  const { data } = await api.get('/activities', { params });
  if (!Array.isArray(data)) throw new Error('Unexpected response from server');
  return data;
}

export async function getWorkout(id: string): Promise<Workout> {
  const { data } = await api.get(`/activities/${id}`);
  return data;
}

export async function syncStrava(): Promise<{ synced: number }> {
  const { data } = await api.post('/activities/sync');
  return data;
}

export async function importFile(type: 'apple-health' | 'gpx' | 'csv', file: File): Promise<void> {
  const form = new FormData();
  form.append('file', file);
  await api.post(`/import/${type}`, form);
}

export function getStravaAuthUrl(): string {
  const base = import.meta.env.VITE_API_URL || '';
  return `${base}/auth/strava/authorize`;
}

export default api;
