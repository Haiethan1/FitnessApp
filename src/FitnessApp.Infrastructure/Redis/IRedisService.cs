namespace FitnessApp.Infrastructure.Redis;

public interface IRedisService
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string value, TimeSpan? expiry = null);
    Task<bool> DeleteAsync(string key);
    Task<long> PublishAsync(string channel, string message);
    Task SubscribeAsync(string channel, Action<string> handler);
}
