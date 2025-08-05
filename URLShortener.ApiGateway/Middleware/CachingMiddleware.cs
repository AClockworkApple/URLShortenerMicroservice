using Microsoft.Extensions.Caching.Distributed;
using System.Text;
using System.Text.Json;

namespace URLShortener.ApiGateway.Middleware
{
    public class CachingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IDistributedCache _cache;
        private readonly ILogger<CachingMiddleware> _logger;
        private readonly IConfiguration _configuration;

        public CachingMiddleware(RequestDelegate next, IDistributedCache cache, ILogger<CachingMiddleware> logger, IConfiguration configuration)
        {
            _next = next;
            _cache = cache;
            _logger = logger;
            _configuration = configuration;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Only cache GET requests for specific endpoints
            if (context.Request.Method != HttpMethods.Get || !ShouldCache(context.Request.Path))
            {
                await _next(context);
                return;
            }

            var cacheKey = GenerateCacheKey(context.Request);
            var cachedResponse = await _cache.GetStringAsync(cacheKey);

            if (!string.IsNullOrEmpty(cachedResponse))
            {
                _logger.LogInformation("Cache hit for: {Path}", context.Request.Path);
                
                var cachedData = JsonSerializer.Deserialize<CachedResponse>(cachedResponse);
                context.Response.StatusCode = cachedData.StatusCode;
                context.Response.ContentType = cachedData.ContentType;
                
                await context.Response.WriteAsync(cachedData.Content);
                return;
            }

            // Capture the response
            var originalBodyStream = context.Response.Body;
            using var responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            await _next(context);

            // Cache successful responses
            if (context.Response.StatusCode == 200)
            {
                responseBody.Seek(0, SeekOrigin.Begin);
                var responseContent = await new StreamReader(responseBody).ReadToEndAsync();
                
                var cacheData = new CachedResponse
                {
                    Content = responseContent,
                    StatusCode = context.Response.StatusCode,
                    ContentType = context.Response.ContentType ?? "application/json"
                };

                var cacheOptions = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(
                        _configuration.GetValue<int>("CacheSettings:ResponseCacheExpirationMinutes", 5))
                };

                await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(cacheData), cacheOptions);
                _logger.LogInformation("Cached response for: {Path}", context.Request.Path);
            }

            // Copy the response back to the original stream
            responseBody.Seek(0, SeekOrigin.Begin);
            await responseBody.CopyToAsync(originalBodyStream);
        }

        private bool ShouldCache(string path)
        {
            // Cache URL info requests but not redirect requests (to maintain click counting)
            return path.Contains("/api/urls/info/") || 
                   path.Contains("/api/users/") ||
                   path.Contains("/api/urls/user/");
        }

        private string GenerateCacheKey(HttpRequest request)
        {
            var keyBuilder = new StringBuilder();
            keyBuilder.Append("gateway:");
            keyBuilder.Append(request.Path.Value?.ToLowerInvariant());
            
            if (request.QueryString.HasValue)
            {
                keyBuilder.Append(request.QueryString.Value);
            }

            return keyBuilder.ToString();
        }

        private class CachedResponse
        {
            public string Content { get; set; } = string.Empty;
            public int StatusCode { get; set; }
            public string ContentType { get; set; } = string.Empty;
        }
    }
}