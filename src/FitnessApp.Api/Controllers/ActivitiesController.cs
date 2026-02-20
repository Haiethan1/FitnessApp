using System.Text.Json;
using FitnessApp.Core.DTOs;
using FitnessApp.Core.Entities;
using FitnessApp.Core.Helpers;
using FitnessApp.Core.Mapping;
using FitnessApp.Infrastructure.Data;
using FitnessApp.Infrastructure.Redis;
using FitnessApp.Infrastructure.Strava;
using FitnessApp.Infrastructure.Strava.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessApp.Api.Controllers;

[ApiController]
[Route("api/activities")]
public class ActivitiesController : ControllerBase
{
    private readonly IStravaApiClient _strava;
    private readonly AppDbContext _db;
    private readonly IRedisService _redis;
    private readonly ILogger<ActivitiesController> _logger;

    public ActivitiesController(
        IStravaApiClient strava,
        AppDbContext db,
        IRedisService redis,
        ILogger<ActivitiesController> logger)
    {
        _strava = strava;
        _db = db;
        _redis = redis;
        _logger = logger;
    }

    /// <summary>
    /// Syncs recent activities from Strava for the given user.
    /// </summary>
    [HttpPost("sync")]
    public async Task<IActionResult> Sync([FromQuery] Guid userId)
    {
        var user = await _db.Users
            .Include(u => u.DiscordChannelMappings)
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
            return NotFound(new { error = "User not found" });

        var hasToken = await _db.StravaTokens.AnyAsync(t => t.UserId == userId);
        if (!hasToken)
            return BadRequest(new { error = "User has no Strava connection" });

        var activities = await _strava.GetActivitiesAsync(userId);
        var synced = 0;

        foreach (var activity in activities)
        {
            var externalId = activity.Id.ToString();
            var exists = await _db.Workouts.AnyAsync(w => w.ExternalId == externalId);
            if (exists)
                continue;

            var workout = await CreateWorkoutFromStravaActivity(userId, activity);
            _db.Workouts.Add(workout);
            await _db.SaveChangesAsync();

            await PublishNewWorkoutAsync(workout, user);
            synced++;
        }

        _logger.LogInformation("Synced {Count} activities from Strava for user {UserId}", synced, userId);
        return Ok(new { synced });
    }

    /// <summary>
    /// Gets all workouts for a user with optional filters.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetWorkouts(
        [FromQuery] Guid userId,
        [FromQuery] WorkoutCategory? category = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var query = _db.Workouts
            .Include(w => w.Summary)
            .Where(w => w.UserId == userId);

        if (category.HasValue)
            query = query.Where(w => w.Category == category.Value);

        var workouts = await query
            .OrderByDescending(w => w.StartDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(workouts);
    }

    /// <summary>
    /// Gets a single workout with all related data.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetWorkout(Guid id)
    {
        var workout = await _db.Workouts
            .Include(w => w.Summary)
            .Include(w => w.ActivityPoints.OrderBy(p => p.Timestamp))
            .Include(w => w.HeartRatePoints.OrderBy(p => p.Timestamp))
            .FirstOrDefaultAsync(w => w.Id == id);

        if (workout is null)
            return NotFound();

        return Ok(workout);
    }

    private async Task<Workout> CreateWorkoutFromStravaActivity(Guid userId, StravaActivity activity)
    {
        var mapped = ActivityTypeMapper.FromStrava(activity.SportType);

        var workout = new Workout
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Source = WorkoutSource.Strava,
            Category = mapped.Category,
            ActivityType = mapped.ActivityType,
            StartDate = activity.StartDate,
            DurationSeconds = activity.MovingTime,
            CaloriesBurned = activity.Calories.HasValue ? (int)activity.Calories.Value : null,
            Notes = null,
            ExternalId = activity.Id.ToString(),
            CreatedAt = DateTime.UtcNow
        };

        // Create summary if we have distance, elevation, or heart rate data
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

        // Decode GPS polyline into activity points
        var polyline = activity.Map?.Polyline ?? activity.Map?.SummaryPolyline;
        if (!string.IsNullOrEmpty(polyline))
        {
            var points = PolylineDecoder.Decode(polyline);
            foreach (var (lat, lng) in points)
            {
                workout.ActivityPoints.Add(new ActivityPoint
                {
                    Id = Guid.NewGuid(),
                    Latitude = lat,
                    Longitude = lng,
                    Timestamp = activity.StartDate // Polylines don't have per-point timestamps
                });
            }
        }

        // Try to fetch detailed streams (HR, latlng, altitude) for richer data
        try
        {
            var streams = await _strava.GetActivityStreamsAsync(
                userId, activity.Id, ["heartrate", "latlng", "altitude", "time"]);

            ApplyStreamsToWorkout(workout, streams, activity.StartDate);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch streams for activity {ActivityId}, using summary data only",
                activity.Id);
        }

        return workout;
    }

    private static void ApplyStreamsToWorkout(Workout workout, List<StravaStream> streams, DateTime startDate)
    {
        var timeStream = streams.FirstOrDefault(s => s.Type == "time")?.Data;
        var hrStream = streams.FirstOrDefault(s => s.Type == "heartrate")?.Data;
        var latlngStream = streams.FirstOrDefault(s => s.Type == "latlng")?.Data;
        var altitudeStream = streams.FirstOrDefault(s => s.Type == "altitude")?.Data;

        // If we have detailed latlng stream, replace polyline-decoded points
        if (latlngStream is not null && latlngStream.Count > 0)
        {
            workout.ActivityPoints.Clear();
            for (int i = 0; i < latlngStream.Count; i++)
            {
                var coords = latlngStream[i] as JsonElement? ?? default;
                if (coords.ValueKind != JsonValueKind.Array) continue;

                var lat = coords[0].GetDouble();
                var lng = coords[1].GetDouble();
                var alt = altitudeStream is not null && i < altitudeStream.Count
                    ? (altitudeStream[i] as JsonElement?)?.GetDouble()
                    : null;
                var timestamp = timeStream is not null && i < timeStream.Count
                    ? startDate.AddSeconds((timeStream[i] as JsonElement?)?.GetInt32() ?? 0)
                    : startDate;

                workout.ActivityPoints.Add(new ActivityPoint
                {
                    Id = Guid.NewGuid(),
                    Latitude = lat,
                    Longitude = lng,
                    AltitudeMeters = alt,
                    Timestamp = timestamp
                });
            }
        }

        // Heart rate stream
        if (hrStream is not null && hrStream.Count > 0)
        {
            for (int i = 0; i < hrStream.Count; i++)
            {
                var bpm = (hrStream[i] as JsonElement?)?.GetInt32() ?? 0;
                if (bpm <= 0) continue;

                var timestamp = timeStream is not null && i < timeStream.Count
                    ? startDate.AddSeconds((timeStream[i] as JsonElement?)?.GetInt32() ?? 0)
                    : startDate;

                workout.HeartRatePoints.Add(new HeartRatePoint
                {
                    Id = Guid.NewGuid(),
                    BeatsPerMinute = bpm,
                    Timestamp = timestamp
                });
            }
        }
    }

    private async Task PublishNewWorkoutAsync(Workout workout, User user)
    {
        var channels = user.DiscordChannelMappings
            .Select(m => new ChannelTarget { GuildId = m.GuildId, ChannelId = m.ChannelId })
            .ToList();

        if (channels.Count == 0)
            return;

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
    }
}
