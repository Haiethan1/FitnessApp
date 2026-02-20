using FitnessApp.Core.Entities;

namespace FitnessApp.Core.DTOs;

public class NewWorkoutMessage
{
    public Guid WorkoutId { get; set; }
    public Guid UserId { get; set; }
    public string ActivityType { get; set; } = string.Empty;
    public WorkoutCategory Category { get; set; }
    public WorkoutSource Source { get; set; }
    public DateTime StartDate { get; set; }
    public int DurationSeconds { get; set; }
    public int? CaloriesBurned { get; set; }
    public double? DistanceMeters { get; set; }
    public double? ElevationGainMeters { get; set; }
    public int? AvgHeartRate { get; set; }
    public int? MaxHeartRate { get; set; }
    public List<ChannelTarget> Channels { get; set; } = [];
}

public class ChannelTarget
{
    public string GuildId { get; set; } = string.Empty;
    public string ChannelId { get; set; } = string.Empty;
}
