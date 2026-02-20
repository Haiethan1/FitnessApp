using System.Net.Http.Json;
using FitnessApp.Infrastructure.Data;
using FitnessApp.Infrastructure.Metrics;
using FitnessApp.Infrastructure.Redis;
using FitnessApp.Infrastructure.Strava.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FitnessApp.Infrastructure.Strava;

public class StravaApiClient : IStravaApiClient
{
    private readonly HttpClient _httpClient;
    private readonly IRedisService _redis;
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly ILogger<StravaApiClient> _logger;

    private const string BaseUrl = "https://www.strava.com/api/v3";
    private const string TokenUrl = "https://www.strava.com/oauth/token";
    private const string TokenCachePrefix = "strava:token:";

    public StravaApiClient(
        HttpClient httpClient,
        IRedisService redis,
        AppDbContext db,
        IConfiguration config,
        ILogger<StravaApiClient> logger)
    {
        _httpClient = httpClient;
        _redis = redis;
        _db = db;
        _config = config;
        _logger = logger;
    }

    public async Task<StravaTokenResponse> ExchangeCodeAsync(string code)
    {
        var response = await _httpClient.PostAsJsonAsync(TokenUrl, new
        {
            client_id = _config["Strava:ClientId"],
            client_secret = _config["Strava:ClientSecret"],
            code,
            grant_type = "authorization_code"
        });

        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<StravaTokenResponse>())!;
    }

    public async Task<StravaTokenResponse> RefreshTokenAsync(string refreshToken)
    {
        var response = await _httpClient.PostAsJsonAsync(TokenUrl, new
        {
            client_id = _config["Strava:ClientId"],
            client_secret = _config["Strava:ClientSecret"],
            refresh_token = refreshToken,
            grant_type = "refresh_token"
        });

        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<StravaTokenResponse>())!;
    }

    public async Task<StravaAthlete> GetAthleteAsync(Guid userId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"{BaseUrl}/athlete");
        await SetAuthHeaderAsync(request, userId);

        AppMetrics.StravaApiCalls.Inc();
        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<StravaAthlete>())!;
    }

    public async Task<List<StravaActivity>> GetActivitiesAsync(Guid userId, int page = 1, int perPage = 30)
    {
        var request = new HttpRequestMessage(HttpMethod.Get,
            $"{BaseUrl}/athlete/activities?page={page}&per_page={perPage}");
        await SetAuthHeaderAsync(request, userId);

        AppMetrics.StravaApiCalls.Inc();
        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<StravaActivity>>())!;
    }

    public async Task<StravaActivityDetail> GetActivityAsync(Guid userId, long activityId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"{BaseUrl}/activities/{activityId}");
        await SetAuthHeaderAsync(request, userId);

        AppMetrics.StravaApiCalls.Inc();
        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<StravaActivityDetail>())!;
    }

    public async Task<List<StravaStream>> GetActivityStreamsAsync(Guid userId, long activityId, string[] streamTypes)
    {
        var keys = string.Join(",", streamTypes);
        var request = new HttpRequestMessage(HttpMethod.Get,
            $"{BaseUrl}/activities/{activityId}/streams?keys={keys}&key_type=time");
        await SetAuthHeaderAsync(request, userId);

        AppMetrics.StravaApiCalls.Inc();
        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<StravaStream>>())!;
    }

    private async Task SetAuthHeaderAsync(HttpRequestMessage request, Guid userId)
    {
        var accessToken = await GetValidAccessTokenAsync(userId);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
    }

    private async Task<string> GetValidAccessTokenAsync(Guid userId)
    {
        // Check Redis cache first
        var cacheKey = $"{TokenCachePrefix}{userId}";
        var cached = await _redis.GetAsync(cacheKey);
        if (cached is not null)
            return cached;

        // Fetch from DB
        var token = await _db.StravaTokens
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.ExpiresAt)
            .FirstOrDefaultAsync()
            ?? throw new InvalidOperationException($"No Strava token found for user {userId}");

        // Refresh if expired (with 60s buffer)
        if (token.ExpiresAt <= DateTime.UtcNow.AddSeconds(60))
        {
            _logger.LogInformation("Refreshing expired Strava token for user {UserId}", userId);
            var refreshed = await RefreshTokenAsync(token.RefreshToken);

            token.AccessToken = refreshed.AccessToken;
            token.RefreshToken = refreshed.RefreshToken;
            token.ExpiresAt = DateTimeOffset.FromUnixTimeSeconds(refreshed.ExpiresAt).UtcDateTime;
            await _db.SaveChangesAsync();
        }

        // Cache with TTL until expiry (minus 60s buffer)
        var ttl = token.ExpiresAt - DateTime.UtcNow - TimeSpan.FromSeconds(60);
        if (ttl > TimeSpan.Zero)
            await _redis.SetAsync(cacheKey, token.AccessToken, ttl);

        return token.AccessToken;
    }
}
