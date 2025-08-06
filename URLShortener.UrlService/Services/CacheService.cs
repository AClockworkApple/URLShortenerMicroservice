using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;
using StackExchange.Redis;

namespace URLShortener.UrlService.Services
{
    public interface ICacheService
    {
        Task<T?> GetAsync<T>(string key);
        Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);
        Task RemoveAsync(string key);
        Task RemoveByPatternAsync(string pattern);
        Task<bool> ExistsAsync(string key);
        Task IncrementAsync(string key, long value = 1, TimeSpan? expiration = null);
        Task<long> GetCounterAsync(string key);
    }

    public class CacheService : ICacheService
    {
        private readonly IDistributedCache _distributedCache;
        private readonly IConnectionMultiplexer _redis;
        private readonly ILogger<CacheService> _logger;
        private readonly IDatabase _database;

        public CacheService(
            IDistributedCache distributedCache,
            IConnectionMultiplexer redis,
            ILogger<CacheService> logger)
        {
            _distributedCache = distributedCache;
            _redis = redis;
            _logger = logger;
            _database = _redis.GetDatabase();
        }

        public async Task<T?> GetAsync<T>(string key)
        {
            try
            {
                var cachedValue = await _distributedCache.GetStringAsync(key);
                if (string.IsNullOrEmpty(cachedValue))
                    return default(T);

                return JsonSerializer.Deserialize<T>(cachedValue);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving cache key: {Key}", key);
                return default(T);
            }
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
        {
            try
            {
                var serializedValue = JsonSerializer.Serialize(value);
                var options = new DistributedCacheEntryOptions();

                if (expiration.HasValue)
                {
                    options.SetAbsoluteExpiration(expiration.Value);
                }
                else
                {
                    options.SetAbsoluteExpiration(TimeSpan.FromMinutes(60)); // Default 60 minutes for URLs
                }

                await _distributedCache.SetStringAsync(key, serializedValue, options);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting cache key: {Key}", key);
            }
        }

        public async Task RemoveAsync(string key)
        {
            try
            {
                await _distributedCache.RemoveAsync(key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing cache key: {Key}", key);
            }
        }

        public async Task RemoveByPatternAsync(string pattern)
        {
            try
            {
                var server = _redis.GetServer(_redis.GetEndPoints().First());
                var keys = server.Keys(pattern: pattern);

                foreach (var key in keys)
                {
                    await _database.KeyDeleteAsync(key);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing cache keys by pattern: {Pattern}", pattern);
            }
        }

        public async Task<bool> ExistsAsync(string key)
        {
            try
            {
                var cachedValue = await _distributedCache.GetStringAsync(key);
                return !string.IsNullOrEmpty(cachedValue);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking cache key existence: {Key}", key);
                return false;
            }
        }

        public async Task IncrementAsync(string key, long value = 1, TimeSpan? expiration = null)
        {
            try
            {
                await _database.StringIncrementAsync(key, value);
                if (expiration.HasValue)
                {
                    await _database.KeyExpireAsync(key, expiration.Value);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error incrementing cache key: {Key}", key);
            }
        }

        public async Task<long> GetCounterAsync(string key)
        {
            try
            {
                var value = await _database.StringGetAsync(key);
                return value.HasValue ? (long)value : 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting counter for key: {Key}", key);
                return 0;
            }
        }
    }

    // Cache key constants for URL service
    public static class UrlCacheKeys
    {
        public const string URL_PREFIX = "url:";
        public const string URL_REDIRECT = "url:redirect:{0}";
        public const string URL_INFO = "url:info:{0}";
        public const string URL_AVAILABILITY = "url:available:{0}";
        public const string USER_URLS = "url:user:{0}";
        public const string URL_CLICKS = "url:clicks:{0}";
        public const string POPULAR_URLS = "url:popular";
        public const string URL_STATS = "url:stats:{0}";
    }
}