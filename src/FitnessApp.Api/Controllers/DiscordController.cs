using FitnessApp.Core.Entities;
using FitnessApp.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessApp.Api.Controllers;

[ApiController]
[Route("api/discord")]
public class DiscordController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly ILogger<DiscordController> _logger;

    public DiscordController(AppDbContext db, IConfiguration config, ILogger<DiscordController> logger)
    {
        _db = db;
        _config = config;
        _logger = logger;
    }

    /// <summary>
    /// Create or get a user by Discord ID. Called by the bot when a user runs /connect.
    /// </summary>
    [HttpPost("users")]
    public async Task<IActionResult> CreateOrGetUser([FromBody] CreateDiscordUserRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.DiscordId == request.DiscordId);

        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                DiscordId = request.DiscordId,
                DisplayName = request.DisplayName,
                CreatedAt = DateTime.UtcNow
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            _logger.LogInformation("Created user {UserId} for Discord user {DiscordId}", user.Id, request.DiscordId);
        }

        return Ok(new { userId = user.Id, displayName = user.DisplayName });
    }

    /// <summary>
    /// Generate a Strava OAuth URL for a Discord user.
    /// </summary>
    [HttpGet("oauth-url")]
    public async Task<IActionResult> GetOAuthUrl([FromQuery] string discordId)
    {
        // Ensure user exists
        var user = await _db.Users.FirstOrDefaultAsync(u => u.DiscordId == discordId);
        if (user is null)
            return NotFound(new { error = "User not found. Run /connect first." });

        var hasToken = await _db.StravaTokens.AnyAsync(t => t.UserId == user.Id);

        var clientId = _config["Strava:ClientId"];
        var redirectUri = _config["Strava:RedirectUri"];

        var url = $"https://www.strava.com/oauth/authorize" +
            $"?client_id={clientId}" +
            $"&response_type=code" +
            $"&redirect_uri={Uri.EscapeDataString(redirectUri!)}" +
            $"&scope=activity:read_all" +
            $"&state={Uri.EscapeDataString(discordId)}";

        return Ok(new { url, alreadyConnected = hasToken });
    }

    /// <summary>
    /// Add a Discord channel mapping for a user.
    /// </summary>
    [HttpPost("channel-mappings")]
    public async Task<IActionResult> AddChannelMapping([FromBody] AddChannelMappingRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.DiscordId == request.DiscordId);
        if (user is null)
            return NotFound(new { error = "User not found" });

        // Check for duplicate
        var exists = await _db.DiscordChannelMappings.AnyAsync(m =>
            m.UserId == user.Id && m.GuildId == request.GuildId && m.ChannelId == request.ChannelId);
        if (exists)
            return Conflict(new { error = "This channel mapping already exists" });

        var mapping = new DiscordChannelMapping
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            GuildId = request.GuildId,
            ChannelId = request.ChannelId,
            CreatedAt = DateTime.UtcNow
        };

        _db.DiscordChannelMappings.Add(mapping);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Added channel mapping {MappingId}: guild {GuildId} channel {ChannelId} for user {UserId}",
            mapping.Id, request.GuildId, request.ChannelId, user.Id);

        return Created($"/api/discord/channel-mappings/{mapping.Id}", new
        {
            id = mapping.Id,
            guildId = mapping.GuildId,
            channelId = mapping.ChannelId
        });
    }

    /// <summary>
    /// List channel mappings for a Discord user.
    /// </summary>
    [HttpGet("channel-mappings")]
    public async Task<IActionResult> GetChannelMappings([FromQuery] string discordId)
    {
        var user = await _db.Users
            .Include(u => u.DiscordChannelMappings)
            .FirstOrDefaultAsync(u => u.DiscordId == discordId);

        if (user is null)
            return NotFound(new { error = "User not found" });

        var mappings = user.DiscordChannelMappings.Select(m => new
        {
            id = m.Id,
            guildId = m.GuildId,
            channelId = m.ChannelId,
            createdAt = m.CreatedAt
        });

        return Ok(mappings);
    }

    /// <summary>
    /// Remove a channel mapping.
    /// </summary>
    [HttpDelete("channel-mappings/{id:guid}")]
    public async Task<IActionResult> RemoveChannelMapping(Guid id)
    {
        var mapping = await _db.DiscordChannelMappings.FindAsync(id);
        if (mapping is null)
            return NotFound();

        _db.DiscordChannelMappings.Remove(mapping);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Removed channel mapping {MappingId}", id);
        return NoContent();
    }

    /// <summary>
    /// Delete a user and all their data by Discord ID.
    /// </summary>
    [HttpDelete("users/{discordId}")]
    public async Task<IActionResult> DeleteUser(string discordId)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.DiscordId == discordId);
        if (user is null)
            return NotFound(new { error = "User not found" });

        _db.Users.Remove(user); // Cascade deletes everything
        await _db.SaveChangesAsync();

        _logger.LogInformation("Deleted user {UserId} (Discord {DiscordId}) and all associated data",
            user.Id, discordId);
        return NoContent();
    }
}

public record CreateDiscordUserRequest(string DiscordId, string DisplayName);
public record AddChannelMappingRequest(string DiscordId, string GuildId, string ChannelId);
