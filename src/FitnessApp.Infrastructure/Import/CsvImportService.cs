using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using CsvHelper.Configuration.Attributes;
using FitnessApp.Core.DTOs;
using FitnessApp.Core.Entities;
using FitnessApp.Core.Mapping;
using FitnessApp.Infrastructure.Data;
using Microsoft.Extensions.Logging;

namespace FitnessApp.Infrastructure.Import;

public class CsvImportService : IImportService
{
    private readonly AppDbContext _db;
    private readonly ILogger<CsvImportService> _logger;

    public CsvImportService(AppDbContext db, ILogger<CsvImportService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<ImportResult> ImportAsync(Stream fileStream, Guid userId)
    {
        var result = new ImportResult();

        using var reader = new StreamReader(fileStream);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HeaderValidated = null,
            MissingFieldFound = null,
            PrepareHeaderForMatch = args => args.Header.Trim().ToLowerInvariant()
        });

        List<CsvWorkoutRow> rows;
        try
        {
            rows = csv.GetRecords<CsvWorkoutRow>().ToList();
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Failed to parse CSV: {ex.Message}");
            return result;
        }

        for (int i = 0; i < rows.Count; i++)
        {
            try
            {
                var workout = ParseRow(rows[i], userId);
                if (workout is null)
                {
                    result.Errors.Add($"Row {i + 2}: could not parse (missing date or type)");
                    continue;
                }

                _db.Workouts.Add(workout);
                result.WorkoutsCreated++;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Row {i + 2}: {ex.Message}");
            }
        }

        if (result.WorkoutsCreated > 0)
            await _db.SaveChangesAsync();

        _logger.LogInformation("CSV import: {Created} workouts created, {Errors} errors",
            result.WorkoutsCreated, result.Errors.Count);

        return result;
    }

    private static Workout? ParseRow(CsvWorkoutRow row, Guid userId)
    {
        if (string.IsNullOrWhiteSpace(row.Date) || string.IsNullOrWhiteSpace(row.Type))
            return null;

        var startDate = DateTime.Parse(row.Date, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
        var mapped = ActivityTypeMapper.FromString(row.Type);

        var workout = new Workout
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Source = WorkoutSource.CSV,
            Category = mapped.Category,
            ActivityType = mapped.ActivityType,
            StartDate = startDate,
            DurationSeconds = row.DurationMinutes.HasValue ? (int)(row.DurationMinutes.Value * 60) : 0,
            CaloriesBurned = row.Calories,
            Notes = row.Notes,
            CreatedAt = DateTime.UtcNow
        };

        // Create summary if distance or heart rate provided
        if (row.DistanceKm.HasValue || row.AvgHeartRate.HasValue)
        {
            workout.Summary = new WorkoutSummary
            {
                Id = Guid.NewGuid(),
                DistanceMeters = row.DistanceKm.HasValue ? row.DistanceKm.Value * 1000 : null,
                ElevationGainMeters = row.ElevationGainMeters,
                AvgHeartRate = row.AvgHeartRate,
                MaxHeartRate = row.MaxHeartRate,
                AvgPaceSecondsPerKm = row.DistanceKm > 0 && row.DurationMinutes > 0
                    ? (row.DurationMinutes.Value * 60) / row.DistanceKm.Value
                    : null
            };
        }

        return workout;
    }
}

/// <summary>
/// Expected CSV columns (case-insensitive, flexible):
/// date, type, duration_minutes, distance_km, elevation_gain_meters,
/// calories, avg_heart_rate, max_heart_rate, notes
/// </summary>
public class CsvWorkoutRow
{
    [Name("date")]
    public string? Date { get; set; }

    [Name("type")]
    public string? Type { get; set; }

    [Name("duration_minutes", "duration")]
    public double? DurationMinutes { get; set; }

    [Name("distance_km", "distance")]
    public double? DistanceKm { get; set; }

    [Name("elevation_gain_meters", "elevation", "elevation_gain")]
    public double? ElevationGainMeters { get; set; }

    [Name("calories")]
    public int? Calories { get; set; }

    [Name("avg_heart_rate", "avg_hr")]
    public int? AvgHeartRate { get; set; }

    [Name("max_heart_rate", "max_hr")]
    public int? MaxHeartRate { get; set; }

    [Name("notes")]
    public string? Notes { get; set; }
}
