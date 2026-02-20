using StackExchange.Redis;

namespace FitnessApp.Infrastructure.Redis;

public class RedisService : IRedisService
{
    private readonly IConnectionMultiplexer _redis;

    public RedisService(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    public async Task<string?> GetAsync(string key)
    {
        var db = _redis.GetDatabase();
        var value = await db.StringGetAsync(key);
        return value.HasValue ? value.ToString() : null;
    }

    public async Task SetAsync(string key, string value, TimeSpan? expiry = null)
    {
        var db = _redis.GetDatabase();
        if (expiry.HasValue)
            await db.StringSetAsync(key, value, new Expiration(expiry.Value));
        else
            await db.StringSetAsync(key, value);
    }

    public async Task<bool> DeleteAsync(string key)
    {
        var db = _redis.GetDatabase();
        return await db.KeyDeleteAsync(key);
    }

    public async Task<long> PublishAsync(string channel, string message)
    {
        var subscriber = _redis.GetSubscriber();
        return await subscriber.PublishAsync(RedisChannel.Literal(channel), message);
    }

    public async Task SubscribeAsync(string channel, Action<string> handler)
    {
        var subscriber = _redis.GetSubscriber();
        await subscriber.SubscribeAsync(RedisChannel.Literal(channel), (_, value) =>
        {
            if (value.HasValue)
                handler(value.ToString());
        });
    }
}
