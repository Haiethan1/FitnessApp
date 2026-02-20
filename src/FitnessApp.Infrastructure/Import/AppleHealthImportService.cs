using System.Globalization;
using System.Xml.Linq;
using FitnessApp.Core.DTOs;
using FitnessApp.Core.Entities;
using FitnessApp.Core.Mapping;
using FitnessApp.Infrastructure.Data;
using Microsoft.Extensions.Logging;

namespace FitnessApp.Infrastructure.Import;

public class AppleHealthImportService : IImportService
{
    private readonly AppDbContext _db;
    private readonly ILogger<AppleHealthImportService> _logger;

    public AppleHealthImportService(AppDbContext db, ILogger<AppleHealthImportService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<ImportResult> ImportAsync(Stream fileStream, Guid userId)
    {
        var result = new ImportResult();

        XDocument doc;
        try
        {
            doc = await XDocument.LoadAsync(fileStream, LoadOptions.None, CancellationToken.None);
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Failed to parse XML: {ex.Message}");
            return result;
        }

        var workoutElements = doc.Descendants("Workout");

        foreach (var element in workoutElements)
        {
            try
            {
                var workout = ParseWorkout(element, userId);
                if (workout is null) continue;

                _db.Workouts.Add(workout);
                result.WorkoutsCreated++;
            }
            catch (Exception ex)
            {
                var type = element.Attribute("workoutActivityType")?.Value ?? "unknown";
                result.Errors.Add($"Failed to parse workout ({type}): {ex.Message}");
            }
        }

        if (result.WorkoutsCreated > 0)
            await _db.SaveChangesAsync();

        _logger.LogInformation("Apple Health import: {Created} workouts created, {Errors} errors",
            result.WorkoutsCreated, result.Errors.Count);

        return result;
    }

    private Workout? ParseWorkout(XElement element, Guid userId)
    {
        var activityType = element.Attribute("workoutActivityType")?.Value;
        if (string.IsNullOrEmpty(activityType)) return null;

        var mapped = ActivityTypeMapper.FromAppleHealth(activityType);

        var startDateStr = element.Attribute("startDate")?.Value;
        var endDateStr = element.Attribute("endDate")?.Value;
        if (startDateStr is null || endDateStr is null) return null;

        var startDate = DateTime.Parse(startDateStr, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
        var endDate = DateTime.Parse(endDateStr, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
        var duration = (int)(endDate - startDate).TotalSeconds;

        var workout = new Workout
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Source = WorkoutSource.AppleHealth,
            Category = mapped.Category,
            ActivityType = mapped.ActivityType,
            StartDate = startDate,
            DurationSeconds = duration,
            CaloriesBurned = ParseOptionalDouble(element, "totalEnergyBurned") is double cal ? (int)cal : null,
            CreatedAt = DateTime.UtcNow
        };

        // Parse summary stats
        var distance = ParseOptionalDouble(element, "totalDistance");
        var elevation = ParseOptionalDouble(element, "totalFlightsClimbed");

        // Heart rate stats from WorkoutStatistics elements
        int? avgHr = null;
        int? maxHr = null;
        foreach (var stat in element.Elements("WorkoutStatistics"))
        {
            var type = stat.Attribute("type")?.Value;
            if (type == "HKQuantityTypeIdentifierHeartRate")
            {
                avgHr = ParseOptionalDouble(stat, "average") is double avg ? (int)avg : null;
                maxHr = ParseOptionalDouble(stat, "maximum") is double max ? (int)max : null;
            }
        }

        if (distance.HasValue || elevation.HasValue || avgHr.HasValue)
        {
            workout.Summary = new WorkoutSummary
            {
                Id = Guid.NewGuid(),
                DistanceMeters = distance.HasValue ? distance.Value * 1000 : null, // Apple Health stores km
                ElevationGainMeters = elevation,
                AvgHeartRate = avgHr,
                MaxHeartRate = maxHr,
                AvgPaceSecondsPerKm = distance > 0 && duration > 0
                    ? duration / distance.Value
                    : null
            };
        }

        // Parse route data from WorkoutRoute elements
        foreach (var route in element.Elements("WorkoutRoute"))
        {
            foreach (var location in route.Elements("Location"))
            {
                var lat = ParseOptionalDouble(location, "latitude");
                var lng = ParseOptionalDouble(location, "longitude");
                if (lat is null || lng is null) continue;

                var timestampStr = location.Attribute("date")?.Value;
                var timestamp = timestampStr is not null
                    ? DateTime.Parse(timestampStr, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal)
                    : startDate;

                workout.ActivityPoints.Add(new ActivityPoint
                {
                    Id = Guid.NewGuid(),
                    Latitude = lat.Value,
                    Longitude = lng.Value,
                    AltitudeMeters = ParseOptionalDouble(location, "altitude"),
                    Timestamp = timestamp
                });
            }
        }

        // Parse heart rate samples
        foreach (var record in element.Elements("HeartRateRecord"))
        {
            var bpm = ParseOptionalDouble(record, "value");
            if (bpm is null) continue;

            var timestampStr = record.Attribute("startDate")?.Value;
            var timestamp = timestampStr is not null
                ? DateTime.Parse(timestampStr, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal)
                : startDate;

            workout.HeartRatePoints.Add(new HeartRatePoint
            {
                Id = Guid.NewGuid(),
                BeatsPerMinute = (int)bpm.Value,
                Timestamp = timestamp
            });
        }

        return workout;
    }

    private static double? ParseOptionalDouble(XElement element, string attributeName)
    {
        var value = element.Attribute(attributeName)?.Value;
        if (value is null) return null;
        return double.TryParse(value, CultureInfo.InvariantCulture, out var result) ? result : null;
    }
}
