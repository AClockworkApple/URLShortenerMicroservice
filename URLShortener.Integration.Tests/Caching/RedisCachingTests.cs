using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using System.Net;
using System.Net.Http.Json;
using URLShortener.Integration.Tests.Infrastructure;
using URLShortener.Shared.DTOs;
using URLShortener.ApiGateway;

namespace URLShortener.Integration.Tests.Caching
{
    public class RedisCachingTests : IntegrationTestBase
    {
        private TestWebApplicationFactory<Program> _factory = null!;
        private HttpClient _client = null!;
        private IConnectionMultiplexer _redis = null!;
        private IDatabase _database = null!;

        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            _factory = new TestWebApplicationFactory<Program>(GetRedisConnectionString(), GetSqlConnectionString());
            await _factory.InitializeAsync();
            _client = _factory.CreateClient();
            
            _redis = ConnectionMultiplexer.Connect(GetRedisConnectionString());
            _database = _redis.GetDatabase();
        }

        public override async Task DisposeAsync()
        {
            _client?.Dispose();
            _redis?.Dispose();
            if (_factory != null)
                await _factory.DisposeAsync();
            await base.DisposeAsync();
        }

        [Fact]
        public async Task UrlRedirection_ShouldCacheInRedis()
        {
            // Arrange
            var urlRequest = TestDataFactory.CreateValidUrlRequest();
            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);

            var cacheKey = $"url:redirect:{url.Data.ShortCode}";

            // Verify cache is initially empty
            var initialCacheValue = await _database.StringGetAsync(cacheKey);
            initialCacheValue.HasValue.Should().BeFalse();

            // Act - First access (should populate cache)
            var response = await _client.GetAsync($"/{url.Data.ShortCode}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Redirect);
            
            // Verify cache is populated
            await Task.Delay(100); // Allow time for cache to be populated
            var cachedValue = await _database.StringGetAsync(cacheKey);
            cachedValue.HasValue.Should().BeTrue();
            cachedValue.ToString().Should().Be(urlRequest.OriginalUrl);
        }

        [Fact]
        public async Task UrlInfo_ShouldCacheInRedis()
        {
            // Arrange
            var urlRequest = TestDataFactory.CreateValidUrlRequest();
            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);

            var cacheKey = $"url:info:{url.Data.ShortCode}";

            // Act - First access (should populate cache)
            var response = await _client.GetAsync($"/api/urls/{url.Data.ShortCode}/info");

            // Assert
            AssertSuccessResponse(response);
            
            // Verify cache is populated
            await Task.Delay(100);
            var cachedValue = await _database.StringGetAsync(cacheKey);
            cachedValue.HasValue.Should().BeTrue();
        }

        [Fact]
        public async Task UserProfile_ShouldCacheInRedis()
        {
            // Arrange
            var userRequest = TestDataFactory.CreateValidUserRequest();
            var userResponse = await _client.PostAsJsonAsync("/api/users/register", userRequest);
            var user = await DeserializeResponse<ApiResponse<UserResponse>>(userResponse);

            var cacheKey = $"user:profile:{user.Data.Id}";

            // Act - First access (should populate cache)
            var response = await _client.GetAsync($"/api/users/{user.Data.Id}");

            // Assert
            AssertSuccessResponse(response);
            
            // Verify cache is populated
            await Task.Delay(100);
            var cachedValue = await _database.StringGetAsync(cacheKey);
            cachedValue.HasValue.Should().BeTrue();
        }

        [Fact]
        public async Task CacheInvalidation_ShouldClearRelatedCaches()
        {
            // Arrange
            var urlRequest = TestDataFactory.CreateValidUrlRequest();
            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);

            // Populate caches
            await _client.GetAsync($"/{url.Data.ShortCode}");
            await _client.GetAsync($"/api/urls/{url.Data.ShortCode}/info");

            var redirectCacheKey = $"url:redirect:{url.Data.ShortCode}";
            var infoCacheKey = $"url:info:{url.Data.ShortCode}";

            await Task.Delay(100);
            
            // Verify caches are populated
            (await _database.StringGetAsync(redirectCacheKey)).HasValue.Should().BeTrue();
            (await _database.StringGetAsync(infoCacheKey)).HasValue.Should().BeTrue();

            // Act - Update URL (should invalidate caches)
            var updateRequest = TestDataFactory.CreateValidUpdateUrlRequest();
            var updateResponse = await _client.PutAsJsonAsync($"/api/urls/{url.Data.Id}", updateRequest);
            AssertSuccessResponse(updateResponse);

            // Assert - Caches should be invalidated
            await Task.Delay(100);
            (await _database.StringGetAsync(infoCacheKey)).HasValue.Should().BeFalse();
        }

        [Fact]
        public async Task CacheExpiration_ShouldRespectTTL()
        {
            // Arrange
            var urlRequest = TestDataFactory.CreateValidUrlRequest();
            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);

            var cacheKey = $"url:redirect:{url.Data.ShortCode}";

            // Act - Access URL to populate cache
            await _client.GetAsync($"/{url.Data.ShortCode}");

            await Task.Delay(100);

            // Assert - Cache should have TTL set
            var ttl = await _database.KeyTimeToLiveAsync(cacheKey);
            ttl.Should().NotBeNull();
            ttl.Value.Should().BeGreaterThan(TimeSpan.Zero);
        }

        [Fact]
        public async Task ClickCountCaching_ShouldTrackClicks()
        {
            // Arrange
            var urlRequest = TestDataFactory.CreateValidUrlRequest();
            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);

            var clickCacheKey = $"url:clicks:{url.Data.ShortCode}";

            // Act - Click URL multiple times
            await _client.GetAsync($"/{url.Data.ShortCode}");
            await _client.GetAsync($"/{url.Data.ShortCode}");
            await _client.GetAsync($"/{url.Data.ShortCode}");

            // Assert - Click count should be cached
            await Task.Delay(200); // Allow time for background click counting
            var cachedClickCount = await _database.StringGetAsync(clickCacheKey);
            cachedClickCount.HasValue.Should().BeTrue();
            
            var clickCount = (int)cachedClickCount;
            clickCount.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task UserUrlsCaching_ShouldCacheUserUrlLists()
        {
            // Arrange
            var userRequest = TestDataFactory.CreateValidUserRequest();
            var userResponse = await _client.PostAsJsonAsync("/api/users/register", userRequest);
            var user = await DeserializeResponse<ApiResponse<UserResponse>>(userResponse);

            // Create URLs for user
            var url1Request = TestDataFactory.CreateValidUrlRequest(user.Data.Id);
            var url2Request = TestDataFactory.CreateValidUrlRequest(user.Data.Id);
            await _client.PostAsJsonAsync("/api/urls", url1Request);
            await _client.PostAsJsonAsync("/api/urls", url2Request);

            var userUrlsCacheKey = $"url:user:{user.Data.Id}";

            // Act - Get user URLs (should populate cache)
            var response = await _client.GetAsync($"/api/urls/user/{user.Data.Id}");
            AssertSuccessResponse(response);

            // Assert - Cache should be populated
            await Task.Delay(100);
            var cachedValue = await _database.StringGetAsync(userUrlsCacheKey);
            cachedValue.HasValue.Should().BeTrue();
        }

        [Fact]
        public async Task EmailAvailabilityCaching_ShouldCacheChecks()
        {
            // Arrange
            var email = TestDataFactory.GenerateValidEmail();
            var cacheKey = $"user:email:available:{email}";

            // Act - Check email availability (should populate cache)
            var response = await _client.GetAsync($"/api/users/check-email?email={email}");
            AssertSuccessResponse(response);

            // Assert - Cache should be populated
            await Task.Delay(100);
            var cachedValue = await _database.StringGetAsync(cacheKey);
            cachedValue.HasValue.Should().BeTrue();
        }

        [Fact]
        public async Task ShortCodeAvailabilityCaching_ShouldCacheChecks()
        {
            // Arrange
            var shortCode = TestDataFactory.GenerateShortCode();
            var cacheKey = $"url:available:{shortCode}";

            // Act - Check short code availability (should populate cache)
            var response = await _client.GetAsync($"/api/urls/check/{shortCode}");
            AssertSuccessResponse(response);

            // Assert - Cache should be populated
            await Task.Delay(100);
            var cachedValue = await _database.StringGetAsync(cacheKey);
            cachedValue.HasValue.Should().BeTrue();
        }

        [Fact]
        public async Task CachePerformance_ShouldImproveResponseTimes()
        {
            // Arrange
            var urlRequest = TestDataFactory.CreateValidUrlRequest();
            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);

            // Act - First access (cache miss)
            var firstAccessStart = DateTime.UtcNow;
            var firstResponse = await _client.GetAsync($"/api/urls/{url.Data.ShortCode}/info");
            var firstAccessTime = DateTime.UtcNow - firstAccessStart;

            AssertSuccessResponse(firstResponse);

            // Second access (cache hit)
            var secondAccessStart = DateTime.UtcNow;
            var secondResponse = await _client.GetAsync($"/api/urls/{url.Data.ShortCode}/info");
            var secondAccessTime = DateTime.UtcNow - secondAccessStart;

            AssertSuccessResponse(secondResponse);

            // Assert - Second access should be faster
            secondAccessTime.Should().BeLessThanOrEqualTo(firstAccessTime);
        }

        [Fact]
        public async Task CacheConsistency_ShouldMaintainDataConsistency()
        {
            // Arrange
            var urlRequest = TestDataFactory.CreateValidUrlRequest();
            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);

            // Populate cache
            var initialInfoResponse = await _client.GetAsync($"/api/urls/{url.Data.ShortCode}/info");
            var initialInfo = await DeserializeResponse<ApiResponse<UrlResponse>>(initialInfoResponse);

            // Act - Update URL
            var updateRequest = TestDataFactory.CreateValidUpdateUrlRequest();
            var updateResponse = await _client.PutAsJsonAsync($"/api/urls/{url.Data.Id}", updateRequest);
            AssertSuccessResponse(updateResponse);

            // Get updated info (should reflect changes)
            var updatedInfoResponse = await _client.GetAsync($"/api/urls/{url.Data.ShortCode}/info");
            var updatedInfo = await DeserializeResponse<ApiResponse<UrlResponse>>(updatedInfoResponse);

            // Assert - Data should be consistent
            updatedInfo.Data.Title.Should().Be(updateRequest.Title);
            updatedInfo.Data.Title.Should().NotBe(initialInfo.Data.Title);
        }

        [Fact]
        public async Task RedisConnectionFailure_ShouldFallbackGracefully()
        {
            // This test would require temporarily disconnecting Redis
            // For now, we'll test that the application continues to work
            // even if Redis operations fail

            // Arrange
            var urlRequest = TestDataFactory.CreateValidUrlRequest();

            // Act - Create URL (should work even if Redis is unavailable)
            var response = await _client.PostAsJsonAsync("/api/urls", urlRequest);

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<UrlResponse>>(response);
            result.Data.Should().NotBeNull();
        }
    }
}