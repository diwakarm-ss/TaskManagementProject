using Microsoft.Extensions.Logging;
using StackExchange.Redis;

using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;
using TaskManagement.Business.Services.Interfaces;

namespace TaskManagement.Repository
{
    public class CacheService : ICacheService
    {
        private readonly IDistributedCache _cache;

        private readonly ILogger<CacheService> _logger;

        public CacheService(IDistributedCache cache, ILogger<CacheService> logger)
        {
            _cache = cache;
            _logger = logger;
        }

        public async Task<T?> GetAsync<T>(string key)
        {
            try
            {
                var cachedData = await _cache.GetStringAsync(key);
                return cachedData == null ? default : JsonSerializer.Deserialize<T>(cachedData);
            }
            catch (RedisException exception)
            {
                _logger.LogWarning(exception, "Redis cache read failed.");
                return default;
            }

        }

        public async Task SetAsync<T>(string key, T value)
        {
            var serializedData = JsonSerializer.Serialize(value);

            try
            {
                await _cache.SetStringAsync(key, serializedData, new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = key.StartsWith("training:project-summary-version:", StringComparison.Ordinal)
                        ? TimeSpan.FromMinutes(15) : TimeSpan.FromMinutes(5)
                });
            }
            catch (RedisException exception)
            {
                _logger.LogWarning(exception, "Redis cache write failed.");
            }
        }

        public async Task RemoveAsync(string key)
        {
            await _cache.RemoveAsync(key);
        }
    }
}
