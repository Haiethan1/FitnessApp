namespace FitnessApp.Core.Entities;

public class ActivityPoint
{
    public Guid Id { get; set; }
    public Guid WorkoutId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? AltitudeMeters { get; set; }
    public DateTime Timestamp { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public Workout Workout { get; set; } = null!;
}
