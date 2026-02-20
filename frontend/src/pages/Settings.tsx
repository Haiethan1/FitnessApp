import { getStravaAuthUrl } from '../lib/api';

export default function Settings() {
  return (
    <div className="max-w-4xl mx-auto px-4 py-8">
      <h1 className="text-2xl font-bold text-white mb-6">Settings</h1>

      {/* Strava Connection */}
      <section className="rounded-lg border border-gray-700 bg-gray-800 p-5 mb-6">
        <h2 className="text-lg font-semibold text-white mb-2">Strava</h2>
        <p className="text-sm text-gray-400 mb-4">
          Connect your Strava account to automatically sync your activities. Once connected,
          new activities will also appear via webhook notifications.
        </p>
        <a
          href={getStravaAuthUrl()}
          className="inline-block px-4 py-2 bg-orange-500 hover:bg-orange-600 text-white rounded-lg text-sm font-medium transition-colors"
        >
          Connect Strava
        </a>
      </section>

      {/* Discord Info */}
      <section className="rounded-lg border border-gray-700 bg-gray-800 p-5">
        <h2 className="text-lg font-semibold text-white mb-2">Discord Notifications</h2>
        <p className="text-sm text-gray-400">
          Manage your Discord notification channels using the bot's slash commands in your Discord server:
        </p>
        <ul className="mt-3 text-sm text-gray-300 space-y-1">
          <li><code className="text-blue-400">/connect</code> — Link your Strava account via Discord</li>
          <li><code className="text-blue-400">/channels add</code> — Add a channel to receive workout notifications</li>
          <li><code className="text-blue-400">/channels remove</code> — Remove a notification channel</li>
          <li><code className="text-blue-400">/channels list</code> — View your active notification channels</li>
          <li><code className="text-blue-400">/delete-account</code> — Delete your account and all data</li>
        </ul>
      </section>
    </div>
  );
}
