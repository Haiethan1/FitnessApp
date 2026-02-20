namespace FitnessApp.Core.Entities;

public class WorkoutSummary
{
    public Guid Id { get; set; }
    public Guid WorkoutId { get; set; }
    public double? DistanceMeters { get; set; }
    public double? ElevationGainMeters { get; set; }
    public int? AvgHeartRate { get; set; }
    public int? MaxHeartRate { get; set; }
    public double? AvgPaceSecondsPerKm { get; set; }
    public double? MaxSpeedMetersPerSecond { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public Workout Workout { get; set; } = null!;
}
