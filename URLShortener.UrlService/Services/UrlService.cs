using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration; // Added using statement
using URLShortener.Shared.DTOs;
using URLShortener.Shared.Interfaces;
using URLShortener.Shared.Models;
using URLShortener.UrlService.Data;

namespace URLShortener.UrlService.Services
{
    /// <summary>
    /// Implementation of URL shortening operations
    /// </summary>
    public class UrlService : IUrlService
    {
        private readonly UrlDbContext _context;
        private readonly ILogger<UrlService> _logger;
        private readonly ICacheService _cacheService;
        private readonly Random _random;
        private readonly string _baseUrl;
        private readonly IConfiguration _configuration;
        private readonly IServiceScopeFactory _scopeFactory;

        /// <summary>
        /// Constructor with dependency injection including cache service
        /// </summary>
        /// <param name="context">Database context</param>
        /// <param name="logger">Logger for diagnostics</param>
        /// <param name="cacheService">Redis cache service for performance</param>
        /// <param name="configuration">Application configuration</param>
        public UrlService(UrlDbContext context, ILogger<UrlService> logger, ICacheService cacheService, IConfiguration configuration, IServiceScopeFactory scopeFactory)
        {
            _context = context;
            _logger = logger;
            _cacheService = cacheService;
            _random = new Random();
            _configuration = configuration;
            _baseUrl = configuration["AppSettings:PublicBaseUrl"] ?? "https://localhost:5280";
            _scopeFactory = scopeFactory;
        }

        /// <summary>
        /// Creates a new shortened URL with caching
        /// </summary>
        public async Task<UrlResponse> CreateShortUrlAsync(CreateUrlRequest request)
        {
            _logger.LogInformation("Creating short URL for: {OriginalUrl}", request.OriginalUrl);
            try
            {
                // Generate short code (use custom or generate new one)
                string shortCode;
                if (!string.IsNullOrEmpty(request.CustomShortCode))
                {
                    // Check if custom short code is available
                    if (!await IsShortCodeAvailableAsync(request.CustomShortCode))
                    {
                        throw new InvalidOperationException($"Short code '{request.CustomShortCode}' is already taken");
                    }
                    shortCode = request.CustomShortCode;
                }
                else
                {
                    // Generate a unique short code
                    shortCode = await GenerateUniqueShortCodeAsync();
                }

                // Create URL entity
                var urlEntity = new UrlEntity
                {
                    OriginalUrl = request.OriginalUrl,
                    ShortCode = shortCode,
                    Title = request.Title,
                    UserId = request.UserId,
                    ExpiresAt = request.ExpiresAt,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                // Save to database
                _context.Urls.Add(urlEntity);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Created short URL with code: {ShortCode}", shortCode);

                var response = MapToResponse(urlEntity);

                // Cache the new URL for fast access
                var redirectCacheKey = string.Format(UrlCacheKeys.URL_REDIRECT, shortCode);
                var infoCacheKey = string.Format(UrlCacheKeys.URL_INFO, shortCode);
                var availabilityCacheKey = string.Format(UrlCacheKeys.URL_AVAILABILITY, shortCode);

                // Cache redirect URL with longer expiration for performance
                var cacheExpiration = TimeSpan.FromMinutes(_configuration.GetValue<int>("CacheSettings:UrlCacheExpirationMinutes", 60));
                await _cacheService.SetAsync(redirectCacheKey, urlEntity.OriginalUrl, cacheExpiration);
                await _cacheService.SetAsync(infoCacheKey, response, cacheExpiration);
                await _cacheService.SetAsync(availabilityCacheKey, false, TimeSpan.FromMinutes(5)); // Short code is now taken

                // Invalidate user URLs cache if user is specified
                if (request.UserId.HasValue)
                {
                    var userUrlsCacheKey = string.Format(UrlCacheKeys.USER_URLS, request.UserId.Value);
                    await _cacheService.RemoveAsync(userUrlsCacheKey);
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating short URL for: {OriginalUrl}", request.OriginalUrl);
                throw;
            }
        }
        /// <summary>
        /// Gets the original URL and increments click count with Redis caching
        /// </summary>
        public async Task<string?> GetOriginalUrlAsync(string shortCode)
        {
            _logger.LogInformation("Getting original URL for short code: {ShortCode}", shortCode);
            try
            {
                // Try to get from cache first
                var cacheKey = string.Format(UrlCacheKeys.URL_REDIRECT, shortCode);
                var cachedUrl = await _cacheService.GetAsync<string>(cacheKey);
                
                if (!string.IsNullOrEmpty(cachedUrl))
                {
                    _logger.LogInformation("Cache hit for short code: {ShortCode}", shortCode);
                    
                    // Increment click count in background (fire and forget)
                    _ = Task.Run(async () => await IncrementClickCountAsync(shortCode));
                    
                    return cachedUrl;
                }

                // Cache miss - get from database
                var urlEntity = await _context.Urls
                    .Where(u => u.ShortCode == shortCode && u.IsActive)
                    .FirstOrDefaultAsync();
                
                if (urlEntity == null)
                {
                    _logger.LogWarning("Short code not found: {ShortCode}", shortCode);
                    // Cache negative result for short time to prevent repeated DB hits
                    await _cacheService.SetAsync(cacheKey, string.Empty, TimeSpan.FromMinutes(5));
                    return null;
                }

                // Check if URL has expired
                if (urlEntity.ExpiresAt.HasValue && urlEntity.ExpiresAt.Value < DateTime.UtcNow)
                {
                    _logger.LogWarning("Short code expired: {ShortCode}", shortCode);
                    // Remove from cache and mark as inactive
                    await _cacheService.RemoveAsync(cacheKey);
                    urlEntity.IsActive = false;
                    await _context.SaveChangesAsync();
                    return null;
                }

                // Increment click count and update last accessed time
                urlEntity.ClickCount++;
                urlEntity.LastAccessedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                // Cache the result with longer TTL for popular URLs
                var cacheExpiration = urlEntity.ClickCount > 100 
                    ? TimeSpan.FromHours(_configuration.GetValue<int>("CacheSettings:PopularUrlCacheExpirationHours", 24))
                    : TimeSpan.FromMinutes(_configuration.GetValue<int>("CacheSettings:UrlCacheExpirationMinutes", 60));
                
                await _cacheService.SetAsync(cacheKey, urlEntity.OriginalUrl, cacheExpiration);

                // Cache click count for analytics
                var clickCacheKey = string.Format(UrlCacheKeys.URL_CLICKS, shortCode);
                await _cacheService.SetAsync(clickCacheKey, urlEntity.ClickCount, TimeSpan.FromMinutes(15));

                _logger.LogInformation("Redirecting {ShortCode} to {OriginalUrl}, clicks: {ClickCount}",
                    shortCode, urlEntity.OriginalUrl, urlEntity.ClickCount);
                return urlEntity.OriginalUrl;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting original URL for: {ShortCode}", shortCode);
                throw;
            }
        }
        /// <summary>
        /// Gets URL information without incrementing click count with Redis caching
        /// </summary>
        public async Task<UrlResponse?> GetUrlInfoAsync(string shortCode)
        {
            _logger.LogInformation("Getting URL info for short code: {ShortCode}", shortCode);
            try
            {
                // Try cache first
                var cacheKey = string.Format(UrlCacheKeys.URL_INFO, shortCode);
                var cachedInfo = await _cacheService.GetAsync<UrlResponse>(cacheKey);
                
                if (cachedInfo != null)
                {
                    _logger.LogInformation("Cache hit for URL info: {ShortCode}", shortCode);
                    return cachedInfo;
                }

                // Cache miss - get from database
                var urlEntity = await _context.Urls
                    .Where(u => u.ShortCode == shortCode && u.IsActive)
                    .FirstOrDefaultAsync();
                
                if (urlEntity == null)
                {
                    _logger.LogWarning("Short code not found: {ShortCode}", shortCode);
                    return null;
                }

                var response = MapToResponse(urlEntity);
                
                // Cache the result
                var cacheExpiration = TimeSpan.FromMinutes(_configuration.GetValue<int>("CacheSettings:UrlCacheExpirationMinutes", 60));
                await _cacheService.SetAsync(cacheKey, response, cacheExpiration);

                _logger.LogInformation("Retrieved and cached URL info for short code: {ShortCode}", shortCode);
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting URL info for short code: {ShortCode}", shortCode);
                throw;
            }
        }
        /// <summary>
        /// Gets all URLs created by a specific user with Redis caching
        /// </summary>
        public async Task<List<UrlResponse>> GetUserUrlsAsync(int userId)
        {
            _logger.LogInformation("Getting URLs for user: {UserId}", userId);
            try
            {
                // Try cache first
                var cacheKey = string.Format(UrlCacheKeys.USER_URLS, userId);
                var cachedUrls = await _cacheService.GetAsync<List<UrlResponse>>(cacheKey);
                
                if (cachedUrls != null)
                {
                    _logger.LogInformation("Cache hit for user URLs: {UserId}", userId);
                    return cachedUrls;
                }

                // Cache miss - get from database
                var urls = await _context.Urls
                    .Where(u => u.UserId == userId && u.IsActive)
                    .OrderByDescending(u => u.CreatedAt)
                    .ToListAsync();

                var response = urls.Select(MapToResponse).ToList();
                
                // Cache the result with shorter TTL since user URLs change more frequently
                var cacheExpiration = TimeSpan.FromMinutes(_configuration.GetValue<int>("CacheSettings:UserUrlsCacheExpirationMinutes", 15));
                await _cacheService.SetAsync(cacheKey, response, cacheExpiration);

                _logger.LogInformation("Retrieved and cached {Count} URLs for user: {UserId}", response.Count, userId);
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting URLs for user: {UserId}", userId);
                throw;
            }
        }
        /// <summary>
        /// Checks if a short code is available for use with Redis caching
        /// </summary>
        public async Task<bool> IsShortCodeAvailableAsync(string shortCode)
        {
            try
            {
                // Try cache first
                var cacheKey = string.Format(UrlCacheKeys.URL_AVAILABILITY, shortCode);
                var cachedAvailability = await _cacheService.GetAsync<bool?>(cacheKey);
                
                if (cachedAvailability.HasValue)
                {
                    _logger.LogInformation("Cache hit for short code availability: {ShortCode}", shortCode);
                    return cachedAvailability.Value;
                }

                // Cache miss - check database
                var isAvailable = !await _context.Urls.AnyAsync(u => u.ShortCode == shortCode);
                
                // Cache the result with short TTL since availability can change quickly
                var cacheExpiration = TimeSpan.FromMinutes(_configuration.GetValue<int>("CacheSettings:ShortCodeAvailabilityCacheMinutes", 5));
                await _cacheService.SetAsync(cacheKey, isAvailable, cacheExpiration);

                return isAvailable;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking short code availability: {ShortCode}", shortCode);
                // Fall back to database check without caching
                return !await _context.Urls.AnyAsync(u => u.ShortCode == shortCode);
            }
        }
        /// <summary>
        /// Updates an existing URL with cache invalidation
        /// </summary>
        public async Task<UrlResponse?> UpdateUrlAsync(int id, CreateUrlRequest request)
        {
            var urlEntity = await _context.Urls.FindAsync(id);
            if (urlEntity == null || !urlEntity.IsActive)
                return null;

            // Update allowed fields
            urlEntity.Title = request.Title;
            urlEntity.ExpiresAt = request.ExpiresAt;

            await _context.SaveChangesAsync();

            // Invalidate related cache entries
            var redirectCacheKey = string.Format(UrlCacheKeys.URL_REDIRECT, urlEntity.ShortCode);
            var infoCacheKey = string.Format(UrlCacheKeys.URL_INFO, urlEntity.ShortCode);
            
            await _cacheService.RemoveAsync(redirectCacheKey);
            await _cacheService.RemoveAsync(infoCacheKey);

            // Invalidate user URLs cache if user is specified
            if (urlEntity.UserId.HasValue)
            {
                var userUrlsCacheKey = string.Format(UrlCacheKeys.USER_URLS, urlEntity.UserId.Value);
                await _cacheService.RemoveAsync(userUrlsCacheKey);
            }

            return MapToResponse(urlEntity);
        }
        /// <summary>
        /// Soft deletes a URL with cache invalidation
        /// </summary>
        public async Task<bool> DeleteUrlAsync(int id, int? userId)
        {
            var urlEntity = await _context.Urls.FindAsync(id);
            if (urlEntity == null)
                return false;

            // Check authorization - users can only delete their own URLs
            if (userId.HasValue && urlEntity.UserId != userId.Value)
                return false;

            urlEntity.IsActive = false;
            await _context.SaveChangesAsync();

            // Invalidate all related cache entries
            var redirectCacheKey = string.Format(UrlCacheKeys.URL_REDIRECT, urlEntity.ShortCode);
            var infoCacheKey = string.Format(UrlCacheKeys.URL_INFO, urlEntity.ShortCode);
            var availabilityCacheKey = string.Format(UrlCacheKeys.URL_AVAILABILITY, urlEntity.ShortCode);
            var clickCacheKey = string.Format(UrlCacheKeys.URL_CLICKS, urlEntity.ShortCode);

            await _cacheService.RemoveAsync(redirectCacheKey);
            await _cacheService.RemoveAsync(infoCacheKey);
            await _cacheService.RemoveAsync(clickCacheKey);
            
            // Mark short code as available again
            await _cacheService.SetAsync(availabilityCacheKey, true, TimeSpan.FromMinutes(5));

            // Invalidate user URLs cache if user is specified
            if (urlEntity.UserId.HasValue)
            {
                var userUrlsCacheKey = string.Format(UrlCacheKeys.USER_URLS, urlEntity.UserId.Value);
                await _cacheService.RemoveAsync(userUrlsCacheKey);
            }

            return true;
        }
        /// <summary>
        /// Generates a unique short code
        /// </summary>
        private async Task<string> GenerateUniqueShortCodeAsync()
        {
            const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            const int codeLength = 6;
            string shortCode;
            int attempts = 0;
            const int maxAttempts = 10;
            do
            {
                shortCode = new string(Enumerable.Repeat(chars, codeLength)
                    .Select(s => s[_random.Next(s.Length)]).ToArray());
                attempts++;
            }
            while (!await IsShortCodeAvailableAsync(shortCode) && attempts < maxAttempts);
            if (attempts >= maxAttempts)
            {
                throw new InvalidOperationException("Unable to generate unique short code after maximum attempts");
            }
            return shortCode;
        }
        /// <summary>
        /// Increments click count in background for cached URLs
        /// </summary>
        private async Task IncrementClickCountAsync(string shortCode)
        {
            try
            {
                var urlEntity = await _context.Urls
                    .Where(u => u.ShortCode == shortCode && u.IsActive)
                    .FirstOrDefaultAsync();
                
                if (urlEntity != null)
                {
                    urlEntity.ClickCount++;
                    urlEntity.LastAccessedAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                    
                    // Update cached click count
                    var clickCacheKey = string.Format(UrlCacheKeys.URL_CLICKS, shortCode);
                    await _cacheService.SetAsync(clickCacheKey, urlEntity.ClickCount, TimeSpan.FromMinutes(15));
                    
                    // Invalidate cached URL info to reflect updated click count
                    var infoCacheKey = string.Format(UrlCacheKeys.URL_INFO, shortCode);
                    await _cacheService.RemoveAsync(infoCacheKey);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error incrementing click count for: {ShortCode}", shortCode);
            }
        }

        /// <summary>
        /// Increments click count in the background using a new DI scope (safe for fire-and-forget)
        /// </summary>
        public void IncrementClickCountInBackground(string shortCode)
        {
            Task.Run(async () =>
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var dbContext = scope.ServiceProvider.GetRequiredService<UrlDbContext>();
                    var cacheService = scope.ServiceProvider.GetRequiredService<ICacheService>();
                    var logger = scope.ServiceProvider.GetRequiredService<ILogger<UrlService>>();
                    try
                    {
                        var urlEntity = await dbContext.Urls
                            .Where(u => u.ShortCode == shortCode && u.IsActive)
                            .FirstOrDefaultAsync();
                        if (urlEntity != null)
                        {
                            urlEntity.ClickCount++;
                            urlEntity.LastAccessedAt = DateTime.UtcNow;
                            await dbContext.SaveChangesAsync();
                            var clickCacheKey = string.Format(UrlCacheKeys.URL_CLICKS, shortCode);
                            await cacheService.SetAsync(clickCacheKey, urlEntity.ClickCount, TimeSpan.FromMinutes(15));
                            var infoCacheKey = string.Format(UrlCacheKeys.URL_INFO, shortCode);
                            await cacheService.RemoveAsync(infoCacheKey);
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Error incrementing click count for: {ShortCode}", shortCode);
                    }
                }
            });
        }

        /// <summary>
        /// Maps URL entity to response DTO
        /// </summary>
        private UrlResponse MapToResponse(UrlEntity entity)
        {
            return new UrlResponse
            {
                Id = entity.Id,
                OriginalUrl = entity.OriginalUrl,
                ShortCode = entity.ShortCode,
                // --- MODIFIED LINE ---
                // Use the configurable base URL instead of hardcoded "https://short.ly/"
                ShortUrl = $"{_baseUrl.TrimEnd('/')}/{entity.ShortCode}",
                // --- END MODIFICATION ---
                Title = entity.Title,
                CreatedAt = entity.CreatedAt,
                ClickCount = entity.ClickCount,
                ExpiresAt = entity.ExpiresAt,
                LastAccessedAt = entity.LastAccessedAt,
                IsActive = entity.IsActive,
                UserId = entity.UserId
            };
        }
    }
}