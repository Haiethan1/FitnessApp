namespace FitnessApp.Core.Entities;

public class User
{
    public Guid Id { get; set; }
    public string? DiscordId { get; set; }
    public string? Email { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<StravaToken> StravaTokens { get; set; } = [];
    public ICollection<Workout> Workouts { get; set; } = [];
    public ICollection<DiscordChannelMapping> DiscordChannelMappings { get; set; } = [];
}
