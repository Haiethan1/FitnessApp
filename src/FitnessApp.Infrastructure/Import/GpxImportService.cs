using System.Globalization;
using System.Xml.Linq;
using FitnessApp.Core.DTOs;
using FitnessApp.Core.Entities;
using FitnessApp.Infrastructure.Data;
using Microsoft.Extensions.Logging;

namespace FitnessApp.Infrastructure.Import;

public class GpxImportService : IImportService
{
    private readonly AppDbContext _db;
    private readonly ILogger<GpxImportService> _logger;

    private static readonly XNamespace Gpx = "http://www.topografix.com/GPX/1/1";

    public GpxImportService(AppDbContext db, ILogger<GpxImportService> logger)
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
            result.Errors.Add($"Failed to parse GPX: {ex.Message}");
            return result;
        }

        // Each <trk> becomes a workout
        var tracks = doc.Descendants(Gpx + "trk").ToList();
        if (tracks.Count == 0)
        {
            // Try without namespace (some GPX files omit it)
            tracks = doc.Descendants("trk").ToList();
        }

        foreach (var track in tracks)
        {
            try
            {
                var workout = ParseTrack(track, userId);
                if (workout is null) continue;

                _db.Workouts.Add(workout);
                result.WorkoutsCreated++;
            }
            catch (Exception ex)
            {
                var name = track.Element(Gpx + "name")?.Value ?? track.Element("name")?.Value ?? "unknown";
                result.Errors.Add($"Failed to parse track '{name}': {ex.Message}");
            }
        }

        if (result.WorkoutsCreated > 0)
            await _db.SaveChangesAsync();

        _logger.LogInformation("GPX import: {Created} workouts created, {Errors} errors",
            result.WorkoutsCreated, result.Errors.Count);

        return result;
    }

    private Workout? ParseTrack(XElement track, Guid userId)
    {
        var points = new List<ActivityPoint>();
        var trackPoints = track.Descendants(Gpx + "trkpt").ToList();
        if (trackPoints.Count == 0)
            trackPoints = track.Descendants("trkpt").ToList();

        if (trackPoints.Count == 0)
            return null;

        foreach (var trkpt in trackPoints)
        {
            var latStr = trkpt.Attribute("lat")?.Value;
            var lonStr = trkpt.Attribute("lon")?.Value;
            if (latStr is null || lonStr is null) continue;

            var lat = double.Parse(latStr, CultureInfo.InvariantCulture);
            var lon = double.Parse(lonStr, CultureInfo.InvariantCulture);

            var eleElement = trkpt.Element(Gpx + "ele") ?? trkpt.Element("ele");
            var timeElement = trkpt.Element(Gpx + "time") ?? trkpt.Element("time");

            double? altitude = eleElement is not null
                ? double.Parse(eleElement.Value, CultureInfo.InvariantCulture)
                : null;

            DateTime timestamp = timeElement is not null
                ? DateTime.Parse(timeElement.Value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal)
                : DateTime.UtcNow;

            points.Add(new ActivityPoint
            {
                Id = Guid.NewGuid(),
                Latitude = lat,
                Longitude = lon,
                AltitudeMeters = altitude,
                Timestamp = timestamp
            });
        }

        if (points.Count == 0) return null;

        var startDate = points[0].Timestamp;
        var endDate = points[^1].Timestamp;
        var duration = (int)(endDate - startDate).TotalSeconds;

        // Calculate total distance from GPS points (Haversine)
        var totalDistance = CalculateTotalDistance(points);

        // Calculate elevation gain
        var elevationGain = CalculateElevationGain(points);

        var trackName = track.Element(Gpx + "name")?.Value
            ?? track.Element("name")?.Value;
        var trackType = track.Element(Gpx + "type")?.Value
            ?? track.Element("type")?.Value
            ?? "Hike";

        // GPX files are typically outdoor activities
        var mapped = Core.Mapping.ActivityTypeMapper.FromString(trackType);

        var workout = new Workout
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Source = WorkoutSource.GPX,
            Category = mapped.Category,
            ActivityType = mapped.ActivityType,
            StartDate = startDate,
            DurationSeconds = duration > 0 ? duration : 0,
            Notes = trackName,
            CreatedAt = DateTime.UtcNow,
            ActivityPoints = points
        };

        workout.Summary = new WorkoutSummary
        {
            Id = Guid.NewGuid(),
            DistanceMeters = totalDistance > 0 ? totalDistance : null,
            ElevationGainMeters = elevationGain > 0 ? elevationGain : null,
            AvgPaceSecondsPerKm = totalDistance > 0 && duration > 0
                ? duration / (totalDistance / 1000.0)
                : null
        };

        return workout;
    }

    private static double CalculateTotalDistance(List<ActivityPoint> points)
    {
        double total = 0;
        for (int i = 1; i < points.Count; i++)
        {
            total += Haversine(
                points[i - 1].Latitude, points[i - 1].Longitude,
                points[i].Latitude, points[i].Longitude);
        }
        return total;
    }

    private static double CalculateElevationGain(List<ActivityPoint> points)
    {
        double gain = 0;
        for (int i = 1; i < points.Count; i++)
        {
            if (points[i].AltitudeMeters.HasValue && points[i - 1].AltitudeMeters.HasValue)
            {
                var diff = points[i].AltitudeMeters!.Value - points[i - 1].AltitudeMeters!.Value;
                if (diff > 0) gain += diff;
            }
        }
        return gain;
    }

    /// <summary>
    /// Haversine formula — returns distance in meters between two lat/lng points.
    /// </summary>
    private static double Haversine(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000; // Earth radius in meters
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
}
