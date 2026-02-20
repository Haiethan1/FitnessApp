namespace FitnessApp.Core.Entities;

public class Workout
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public WorkoutSource Source { get; set; }
    public WorkoutCategory Category { get; set; }
    public string ActivityType { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public int DurationSeconds { get; set; }
    public int? CaloriesBurned { get; set; }
    public string? Notes { get; set; }
    public string? ExternalId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [System.Text.Json.Serialization.JsonIgnore]
    public User User { get; set; } = null!;
    public WorkoutSummary? Summary { get; set; }
    public ICollection<ActivityPoint> ActivityPoints { get; set; } = [];
    public ICollection<HeartRatePoint> HeartRatePoints { get; set; } = [];
}
