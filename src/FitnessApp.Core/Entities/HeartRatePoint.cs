namespace FitnessApp.Core.Entities;

public class HeartRatePoint
{
    public Guid Id { get; set; }
    public Guid WorkoutId { get; set; }
    public int BeatsPerMinute { get; set; }
    public DateTime Timestamp { get; set; }

    public Workout Workout { get; set; } = null!;
}
