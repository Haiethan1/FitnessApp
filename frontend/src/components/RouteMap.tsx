import { MapContainer, TileLayer, Polyline } from 'react-leaflet';
import type { ActivityPoint } from '../lib/api';
import 'leaflet/dist/leaflet.css';

interface RouteMapProps {
  points: ActivityPoint[];
}

export default function RouteMap({ points }: RouteMapProps) {
  if (points.length === 0) {
    return (
      <div className="rounded-lg border border-gray-700 bg-gray-800 p-6 text-center text-gray-500">
        No GPS data available
      </div>
    );
  }

  const positions = points.map(p => [p.latitude, p.longitude] as [number, number]);

  // Calculate bounds center
  const lats = points.map(p => p.latitude);
  const lngs = points.map(p => p.longitude);
  const center: [number, number] = [
    (Math.min(...lats) + Math.max(...lats)) / 2,
    (Math.min(...lngs) + Math.max(...lngs)) / 2,
  ];

  return (
    <div className="rounded-lg overflow-hidden border border-gray-700" style={{ height: 400 }}>
      <MapContainer
        center={center}
        zoom={13}
        scrollWheelZoom={true}
        style={{ height: '100%', width: '100%' }}
      >
        <TileLayer
          attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
          url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
        />
        <Polyline positions={positions} pathOptions={{ color: '#3b82f6', weight: 3 }} />
      </MapContainer>
    </div>
  );
}
