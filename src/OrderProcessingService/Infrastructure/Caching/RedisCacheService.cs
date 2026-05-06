using StackExchange.Redis;
using System.Text.Json;

namespace OrderProcessingService.Infrastructure.Caching
{
    public sealed class RedisCacheService : ICacheService
    {
        private readonly IDatabase _db;
        private readonly ILogger<RedisCacheService> _logger;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public RedisCacheService(IConnectionMultiplexer redis, ILogger<RedisCacheService> logger)
        {
            _db = redis.GetDatabase();
            _logger = logger;
        }

        public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default) where T : class
        {
            try
            {
                var raw = await _db.StringGetAsync(key);
                return raw.HasValue
                    ? JsonSerializer.Deserialize<T>(raw!, JsonOptions)
                    : null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Cache GET failed for key '{Key}' — falling back to database", key);
                return null;
            }
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default) where T : class
        {
            try
            {
                var serialized = JsonSerializer.Serialize(value, JsonOptions);
                await _db.StringSetAsync(key, serialized, ttl);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Cache SET failed for key '{Key}'", key);
            }
        }

        public async Task RemoveAsync(string key, CancellationToken ct = default)
        {
            try
            {
                await _db.KeyDeleteAsync(key);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Cache REMOVE failed for key '{Key}'", key);
            }
        }
    }
}
