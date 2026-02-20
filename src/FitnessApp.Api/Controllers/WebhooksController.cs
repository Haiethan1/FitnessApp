using System.Text.Json;
using FitnessApp.Core.DTOs;
using FitnessApp.Core.Entities;
using FitnessApp.Core.Mapping;
using FitnessApp.Infrastructure.Data;
using FitnessApp.Infrastructure.Metrics;
using FitnessApp.Infrastructure.Redis;
using FitnessApp.Infrastructure.Strava;
using FitnessApp.Infrastructure.Strava.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessApp.Api.Controllers;

[ApiController]
[Route("webhooks/strava")]
public class WebhooksController : ControllerBase
{
    private readonly IStravaApiClient _strava;
    private readonly AppDbContext _db;
    private readonly IRedisService _redis;
    private readonly IConfiguration _config;
    private readonly ILogger<WebhooksController> _logger;

    public WebhooksController(
        IStravaApiClient strava,
        AppDbContext db,
        IRedisService redis,
        IConfiguration config,
        ILogger<WebhooksController> logger)
    {
        _strava = strava;
        _db = db;
        _redis = redis;
        _config = config;
        _logger = logger;
    }

    /// <summary>
    /// Strava webhook subscription validation (GET).
    /// Strava sends this to verify ownership of the callback URL.
    /// </summary>
    [HttpGet]
    public IActionResult Validate(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.challenge")] string? challenge,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken)
    {
        var expectedToken = _config["Strava:WebhookVerifyToken"];

        if (mode == "subscribe" && verifyToken == expectedToken)
        {
            _logger.LogInformation("Strava webhook subscription validated");
            return Ok(new { hub_challenge = challenge });
        }

        _logger.LogWarning("Strava webhook validation failed: mode={Mode}, token mismatch", mode);
        return Unauthorized();
    }

    /// <summary>
    /// Strava webhook event handler (POST).
    /// Called by Strava when activities are created, updated, or deleted.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> HandleEvent([FromBody] StravaWebhookEvent webhookEvent)
    {
        _logger.LogInformation(
            "Strava webhook: {ObjectType} {AspectType} for object {ObjectId} by owner {OwnerId}",
            webhookEvent.ObjectType, webhookEvent.AspectType, webhookEvent.ObjectId, webhookEvent.OwnerId);

        // We only care about activity events
        if (webhookEvent.ObjectType != "activity")
            return Ok();

        AppMetrics.StravaWebhookEvents.WithLabels(webhookEvent.AspectType).Inc();

        // Find the user by their Strava athlete ID
        // The OwnerId in the webhook is the Strava athlete ID
        var token = await _db.StravaTokens
            .Include(t => t.User)
            .ThenInclude(u => u.DiscordChannelMappings)
            .FirstOrDefaultAsync(t => true); // TODO: match by Strava athlete ID stored on user

        if (token is null)
        {
            _logger.LogWarning("No user found for Strava owner {OwnerId}", webhookEvent.OwnerId);
            return Ok();
        }

        var user = token.User;

        switch (webhookEvent.AspectType)
        {
            case "create":
                await HandleActivityCreated(user, webhookEvent.ObjectId);
                break;

            case "delete":
                await HandleActivityDeleted(webhookEvent.ObjectId);
                break;

            case "update":
                // Could re-fetch and update, but for MVP just log it
                _logger.LogInformation("Activity {ActivityId} updated, skipping re-sync", webhookEvent.ObjectId);
                break;
        }

        return Ok();
    }

    private async Task HandleActivityCreated(User user, long activityId)
    {
        var externalId = activityId.ToString();
        if (await _db.Workouts.AnyAsync(w => w.ExternalId == externalId))
        {
            _logger.LogInformation("Activity {ActivityId} already exists, skipping", activityId);
            return;
        }

        var activity = await _strava.GetActivityAsync(user.Id, activityId);
        var mapped = ActivityTypeMapper.FromStrava(activity.SportType);

        var workout = new Workout
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Source = WorkoutSource.Strava,
            Category = mapped.Category,
            ActivityType = mapped.ActivityType,
            StartDate = activity.StartDate,
            DurationSeconds = activity.MovingTime,
            CaloriesBurned = activity.Calories.HasValue ? (int)activity.Calories.Value : null,
            Notes = activity.Description,
            ExternalId = externalId,
            CreatedAt = DateTime.UtcNow
        };

        if (activity.Distance > 0 || activity.TotalElevationGain > 0 ||
            activity.AverageHeartrate.HasValue)
        {
            workout.Summary = new WorkoutSummary
            {
                Id = Guid.NewGuid(),
                DistanceMeters = activity.Distance > 0 ? activity.Distance : null,
                ElevationGainMeters = activity.TotalElevationGain > 0 ? activity.TotalElevationGain : null,
                AvgHeartRate = activity.AverageHeartrate.HasValue ? (int)activity.AverageHeartrate.Value : null,
                MaxHeartRate = activity.MaxHeartrate.HasValue ? (int)activity.MaxHeartrate.Value : null,
                AvgPaceSecondsPerKm = activity.Distance > 0 && activity.MovingTime > 0
                    ? (activity.MovingTime / (activity.Distance / 1000.0))
                    : null,
                MaxSpeedMetersPerSecond = activity.MaxSpeed > 0 ? activity.MaxSpeed : null
            };
        }

        _db.Workouts.Add(workout);
        await _db.SaveChangesAsync();

        // Publish notification
        var channels = user.DiscordChannelMappings
            .Select(m => new ChannelTarget { GuildId = m.GuildId, ChannelId = m.ChannelId })
            .ToList();

        if (channels.Count > 0)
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

            await _redis.PublishAsync("new-workout", JsonSerializer.Serialize(message));
            AppMetrics.DiscordMessagesSent.Inc(channels.Count);
        }

        AppMetrics.WorkoutsImported.WithLabels("Strava").Inc();
        _logger.LogInformation("Ingested activity {ActivityId} as workout {WorkoutId}", activityId, workout.Id);
    }

    private async Task HandleActivityDeleted(long activityId)
    {
        var externalId = activityId.ToString();
        var workout = await _db.Workouts.FirstOrDefaultAsync(w => w.ExternalId == externalId);
        if (workout is null) return;

        _db.Workouts.Remove(workout);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Deleted workout {WorkoutId} (Strava activity {ActivityId})", workout.Id, activityId);
    }
}
