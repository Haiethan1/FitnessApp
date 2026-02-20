namespace FitnessApp.Core.Entities;

public class DiscordChannelMapping
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string GuildId { get; set; } = string.Empty;
    public string ChannelId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
}
