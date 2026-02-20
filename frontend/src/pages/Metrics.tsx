export default function Metrics() {
  const grafanaUrl = import.meta.env.VITE_GRAFANA_URL || '/metrics-dash';

  return (
    <div className="max-w-4xl mx-auto px-4 py-8">
      <h1 className="text-2xl font-bold text-white mb-6">Metrics</h1>

      <div className="rounded-lg border border-gray-700 bg-gray-800 p-5">
        <p className="text-sm text-gray-400 mb-4">
          View application metrics and dashboards in Grafana.
        </p>
        <a
          href={grafanaUrl}
          target="_blank"
          rel="noopener noreferrer"
          className="inline-block px-4 py-2 bg-purple-500 hover:bg-purple-600 text-white rounded-lg text-sm font-medium transition-colors"
        >
          Open Grafana Dashboard
        </a>
      </div>
    </div>
  );
}
