using FitnessApp.Core.Entities;
using FitnessApp.Infrastructure.Data;
using FitnessApp.Infrastructure.Redis;
using FitnessApp.Infrastructure.Strava;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessApp.Api.Controllers;

[ApiController]
[Route("auth/strava")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _config;
    private readonly IStravaApiClient _strava;
    private readonly AppDbContext _db;
    private readonly IRedisService _redis;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IConfiguration config,
        IStravaApiClient strava,
        AppDbContext db,
        IRedisService redis,
        ILogger<AuthController> logger)
    {
        _config = config;
        _strava = strava;
        _db = db;
        _redis = redis;
        _logger = logger;
    }

    /// <summary>
    /// Redirects the user to Strava's OAuth authorization page.
    /// Optional query param: discordId — links the Strava account to an existing Discord user.
    /// </summary>
    [HttpGet("authorize")]
    public IActionResult Authorize([FromQuery] string? discordId)
    {
        var clientId = _config["Strava:ClientId"];
        var redirectUri = _config["Strava:RedirectUri"];

        // Pass discordId through OAuth state so we can link accounts on callback
        var state = discordId ?? "";

        var url = $"https://www.strava.com/oauth/authorize" +
            $"?client_id={clientId}" +
            $"&response_type=code" +
            $"&redirect_uri={Uri.EscapeDataString(redirectUri!)}" +
            $"&scope=activity:read_all" +
            $"&state={Uri.EscapeDataString(state)}";

        return Redirect(url);
    }

    /// <summary>
    /// Strava redirects here after the user grants access.
    /// Exchanges the code for tokens, creates/updates the user, and stores tokens.
    /// </summary>
    [HttpGet("callback")]
    public async Task<IActionResult> Callback([FromQuery] string code, [FromQuery] string? state)
    {
        var tokenResponse = await _strava.ExchangeCodeAsync(code);
        var athlete = tokenResponse.Athlete
            ?? throw new InvalidOperationException("Strava token response did not include athlete data");

        var discordId = !string.IsNullOrEmpty(state) ? state : null;

        // Find or create user
        var user = await FindOrCreateUserAsync(athlete, discordId);

        // Store tokens
        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(tokenResponse.ExpiresAt).UtcDateTime;

        var existingToken = await _db.StravaTokens
            .FirstOrDefaultAsync(t => t.UserId == user.Id);

        if (existingToken is not null)
        {
            existingToken.AccessToken = tokenResponse.AccessToken;
            existingToken.RefreshToken = tokenResponse.RefreshToken;
            existingToken.ExpiresAt = expiresAt;
        }
        else
        {
            _db.StravaTokens.Add(new StravaToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                AccessToken = tokenResponse.AccessToken,
                RefreshToken = tokenResponse.RefreshToken,
                ExpiresAt = expiresAt
            });
        }

        await _db.SaveChangesAsync();

        // Cache access token in Redis
        var ttl = expiresAt - DateTime.UtcNow - TimeSpan.FromSeconds(60);
        if (ttl > TimeSpan.Zero)
            await _redis.SetAsync($"strava:token:{user.Id}", tokenResponse.AccessToken, ttl);

        _logger.LogInformation("Strava OAuth completed for user {UserId} (athlete {AthleteId})",
            user.Id, athlete.Id);

        // Redirect to frontend settings page
        var frontendBaseUrl = _config["Frontend:BaseUrl"] ?? "http://localhost";
        return Redirect($"{frontendBaseUrl}/settings?strava=connected");
    }

    private async Task<User> FindOrCreateUserAsync(
        FitnessApp.Infrastructure.Strava.Models.StravaAthlete athlete,
        string? discordId)
    {
        // If discordId provided, try to find existing Discord user and link
        if (discordId is not null)
        {
            var discordUser = await _db.Users.FirstOrDefaultAsync(u => u.DiscordId == discordId);
            if (discordUser is not null)
            {
                discordUser.DisplayName = $"{athlete.FirstName} {athlete.LastName}".Trim();
                return discordUser;
            }
        }

        // Try to find by existing Strava token (returning user)
        var existingToken = await _db.StravaTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.User != null);

        // For now, check if any user exists (single-user MVP); later, match by athlete ID
        var existingUser = await _db.Users.FirstOrDefaultAsync();
        if (existingUser is not null)
        {
            existingUser.DisplayName = $"{athlete.FirstName} {athlete.LastName}".Trim();
            if (discordId is not null)
                existingUser.DiscordId = discordId;
            return existingUser;
        }

        // Create new user
        var newUser = new User
        {
            Id = Guid.NewGuid(),
            DiscordId = discordId,
            DisplayName = $"{athlete.FirstName} {athlete.LastName}".Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(newUser);
        return newUser;
    }
}
