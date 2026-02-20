using System.Text.Json;
using System.Threading.Channels;
using FitnessApp.Core.DTOs;
using FitnessApp.Core.Entities;
using FitnessApp.Infrastructure.Data;
using FitnessApp.Infrastructure.Metrics;
using FitnessApp.Infrastructure.Redis;
using Prometheus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FitnessApp.Infrastructure.Import;

public class ImportBackgroundService : BackgroundService
{
    private readonly Channel<ImportJob> _channel;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ImportBackgroundService> _logger;

    public ImportBackgroundService(
        Channel<ImportJob> channel,
        IServiceScopeFactory scopeFactory,
        ILogger<ImportBackgroundService> logger)
    {
        _channel = channel;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Import background service started");

        await foreach (var job in _channel.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessJobAsync(job);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process import job for user {UserId}, source {Source}",
                    job.UserId, job.Source);
            }
        }
    }

    private async Task ProcessJobAsync(ImportJob job)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var redis = scope.ServiceProvider.GetRequiredService<IRedisService>();

        IImportService importer = job.Source switch
        {
            WorkoutSource.AppleHealth => new AppleHealthImportService(db,
                scope.ServiceProvider.GetRequiredService<ILogger<AppleHealthImportService>>()),
            WorkoutSource.GPX => new GpxImportService(db,
                scope.ServiceProvider.GetRequiredService<ILogger<GpxImportService>>()),
            WorkoutSource.CSV => new CsvImportService(db,
                scope.ServiceProvider.GetRequiredService<ILogger<CsvImportService>>()),
            _ => throw new NotSupportedException($"Import source {job.Source} not supported")
        };

        using var stream = new MemoryStream(job.FileData);

        ImportResult result;
        using (AppMetrics.ImportDuration.NewTimer())
        {
            result = await importer.ImportAsync(stream, job.UserId);
        }

        _logger.LogInformation(
            "Import complete for user {UserId}: {Created} workouts, {Errors} errors",
            job.UserId, result.WorkoutsCreated, result.Errors.Count);

        if (result.WorkoutsCreated > 0)
        {
            AppMetrics.WorkoutsImported.WithLabels(job.Source.ToString()).Inc(result.WorkoutsCreated);
            await PublishImportedWorkoutsAsync(db, redis, job.UserId);
        }
    }

    private static async Task PublishImportedWorkoutsAsync(AppDbContext db, IRedisService redis, Guid userId)
    {
        var user = await db.Users
            .Include(u => u.DiscordChannelMappings)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null) return;

        var channels = user.DiscordChannelMappings
            .Select(m => new ChannelTarget { GuildId = m.GuildId, ChannelId = m.ChannelId })
            .ToList();

        if (channels.Count == 0) return;

        // Get recently created workouts (last 5 minutes) for this user
        var cutoff = DateTime.UtcNow.AddMinutes(-5);
        var recentWorkouts = await db.Workouts
            .Include(w => w.Summary)
            .Where(w => w.UserId == userId && w.CreatedAt >= cutoff)
            .ToListAsync();

        foreach (var workout in recentWorkouts)
        {
            var message = new NewWorkoutMessage
            {
                WorkoutId = workout.Id,
                UserId = workout.UserId,
                ActivityType = workout.ActivityType,
                Category = workout.Category,
                Source = workout.Source,
                StartDate = workout.StartDate,
                DurationSeconds = workout.DurationSeconds,
                CaloriesBurned = workout.CaloriesBurned,
                DistanceMeters = workout.Summary?.DistanceMeters,
                ElevationGainMeters = workout.Summary?.ElevationGainMeters,
                AvgHeartRate = workout.Summary?.AvgHeartRate,
                MaxHeartRate = workout.Summary?.MaxHeartRate,
                Channels = channels
            };

            await redis.PublishAsync("new-workout", JsonSerializer.Serialize(message));
            AppMetrics.DiscordMessagesSent.Inc(channels.Count);
        }
    }
}
