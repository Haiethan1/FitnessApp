using Prometheus;

namespace FitnessApp.Infrastructure.Metrics;

/// <summary>
/// Central registry of all custom Prometheus metrics for FitnessApp.
/// Instantiated once as static fields — prometheus-net deduplicates by name.
/// </summary>
public static class AppMetrics
{
    /// <summary>Total Strava API HTTP calls made (token exchange, activities, streams, etc.).</summary>
    public static readonly Counter StravaApiCalls = Prometheus.Metrics
        .CreateCounter("strava_api_calls_total", "Total number of Strava API calls made");

    /// <summary>Strava webhook events received, labelled by aspect type (create / update / delete).</summary>
    public static readonly Counter StravaWebhookEvents = Prometheus.Metrics
        .CreateCounter("strava_webhook_events_total", "Total Strava webhook events received",
            new CounterConfiguration { LabelNames = ["event_type"] });

    /// <summary>Workouts imported from any source, labelled by source (Strava / AppleHealth / GPX / CSV).</summary>
    public static readonly Counter WorkoutsImported = Prometheus.Metrics
        .CreateCounter("workouts_imported_total", "Total workouts imported",
            new CounterConfiguration { LabelNames = ["source"] });

    /// <summary>Discord workout notification messages published to Redis (each channel target counts as one).</summary>
    public static readonly Counter DiscordMessagesSent = Prometheus.Metrics
        .CreateCounter("discord_messages_sent_total", "Total Discord workout notifications published");

    /// <summary>Time taken to fully process an import job (parse + save), in seconds.</summary>
    public static readonly Histogram ImportDuration = Prometheus.Metrics
        .CreateHistogram("import_processing_duration_seconds", "Time to process a file import job",
            new HistogramConfiguration
            {
                Buckets = [0.1, 0.5, 1, 5, 10, 30, 60, 120]
            });
}
