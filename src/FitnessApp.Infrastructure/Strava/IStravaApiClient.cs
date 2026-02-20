using FitnessApp.Infrastructure.Strava.Models;

namespace FitnessApp.Infrastructure.Strava;

public interface IStravaApiClient
{
    Task<StravaTokenResponse> ExchangeCodeAsync(string code);
    Task<StravaTokenResponse> RefreshTokenAsync(string refreshToken);
    Task<StravaAthlete> GetAthleteAsync(Guid userId);
    Task<List<StravaActivity>> GetActivitiesAsync(Guid userId, int page = 1, int perPage = 30);
    Task<StravaActivityDetail> GetActivityAsync(Guid userId, long activityId);
    Task<List<StravaStream>> GetActivityStreamsAsync(Guid userId, long activityId, string[] streamTypes);
}
