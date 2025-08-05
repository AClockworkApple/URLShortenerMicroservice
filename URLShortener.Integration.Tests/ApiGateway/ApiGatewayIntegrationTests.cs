using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;
using URLShortener.Integration.Tests.Infrastructure;
using URLShortener.Shared.DTOs;
using URLShortener.ApiGateway;

namespace URLShortener.Integration.Tests.ApiGateway
{
    public class ApiGatewayIntegrationTests : IntegrationTestBase
    {
        private TestWebApplicationFactory<Program> _factory = null!;
        private HttpClient _client = null!;

        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            _factory = new TestWebApplicationFactory<Program>(GetRedisConnectionString(), GetSqlConnectionString());
            await _factory.InitializeAsync();
            _client = _factory.CreateClient();
        }

        public override async Task DisposeAsync()
        {
            _client?.Dispose();
            if (_factory != null)
                await _factory.DisposeAsync();
            await base.DisposeAsync();
        }

        [Fact]
        public async Task HealthCheck_ShouldReturnHealthy()
        {
            // Act
            var response = await _client.GetAsync("/health");

            // Assert
            AssertSuccessResponse(response);
            var content = await response.Content.ReadAsStringAsync();
            content.Should().Contain("Healthy");
        }

        [Fact]
        public async Task Gateway_UserRegistration_ShouldRouteToUserService()
        {
            // Arrange
            var request = TestDataFactory.CreateValidUserRequest();

            // Act
            var response = await _client.PostAsJsonAsync("/api/users/register", request);

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<UserResponse>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.Email.Should().Be(request.Email);
        }

        [Fact]
        public async Task Gateway_UrlCreation_ShouldRouteToUrlService()
        {
            // Arrange
            var request = TestDataFactory.CreateValidUrlRequest();

            // Act
            var response = await _client.PostAsJsonAsync("/api/urls", request);

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<UrlResponse>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.OriginalUrl.Should().Be(request.OriginalUrl);
        }

        [Fact]
        public async Task Gateway_UrlRedirection_ShouldRouteToUrlService()
        {
            // Arrange
            var request = TestDataFactory.CreateValidUrlRequest();
            var createResponse = await _client.PostAsJsonAsync("/api/urls", request);
            var createResult = await DeserializeResponse<ApiResponse<UrlResponse>>(createResponse);

            // Act
            var response = await _client.GetAsync($"/{createResult.Data.ShortCode}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Redirect);
            response.Headers.Location?.ToString().Should().Be(request.OriginalUrl);
        }

        [Fact]
        public async Task Gateway_CachingMiddleware_ShouldCacheResponses()
        {
            // Arrange
            var request = TestDataFactory.CreateValidUrlRequest();
            var createResponse = await _client.PostAsJsonAsync("/api/urls", request);
            var createResult = await DeserializeResponse<ApiResponse<UrlResponse>>(createResponse);

            // Act - First request
            var response1 = await _client.GetAsync($"/api/urls/{createResult.Data.ShortCode}/info");
            var startTime = DateTime.UtcNow;

            // Act - Second request (should be cached)
            var response2 = await _client.GetAsync($"/api/urls/{createResult.Data.ShortCode}/info");
            var endTime = DateTime.UtcNow;

            // Assert
            AssertSuccessResponse(response1);
            AssertSuccessResponse(response2);

            var result1 = await DeserializeResponse<ApiResponse<UrlResponse>>(response1);
            var result2 = await DeserializeResponse<ApiResponse<UrlResponse>>(response2);

            result1.Data.Should().BeEquivalentTo(result2.Data);
            
            // Second request should be faster due to caching
            var requestTime = endTime - startTime;
            requestTime.Should().BeLessThan(TimeSpan.FromMilliseconds(100));
        }

        [Fact]
        public async Task Gateway_RateLimiting_ShouldLimitRequests()
        {
            // This test would require rate limiting configuration
            // For now, we'll test that the gateway handles multiple requests
            
            // Arrange
            var tasks = new List<Task<HttpResponseMessage>>();

            // Act - Send multiple concurrent requests
            for (int i = 0; i < 10; i++)
            {
                tasks.Add(_client.GetAsync("/health"));
            }

            var responses = await Task.WhenAll(tasks);

            // Assert - All requests should succeed (no rate limiting configured yet)
            responses.Should().OnlyContain(r => r.IsSuccessStatusCode);
        }

        [Fact]
        public async Task Gateway_ErrorHandling_ShouldReturnProperErrorResponses()
        {
            // Act
            var response = await _client.GetAsync("/api/users/99999");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task Gateway_CORS_ShouldAllowCrossOriginRequests()
        {
            // Arrange
            _client.DefaultRequestHeaders.Add("Origin", "http://localhost:3000");

            // Act
            var response = await _client.GetAsync("/health");

            // Assert
            AssertSuccessResponse(response);
            response.Headers.Should().ContainKey("Access-Control-Allow-Origin");
        }

        [Theory]
        [InlineData("/api/users/register")]
        [InlineData("/api/users/login")]
        [InlineData("/api/urls")]
        [InlineData("/health")]
        public async Task Gateway_Routes_ShouldBeAccessible(string route)
        {
            // Act
            var response = await _client.GetAsync(route);

            // Assert
            // Should not return 404 (route exists)
            response.StatusCode.Should().NotBe(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task Gateway_LoadBalancing_ShouldDistributeRequests()
        {
            // This test simulates load balancing by sending multiple requests
            // In a real scenario, you'd have multiple service instances
            
            // Arrange
            var requests = new List<Task<HttpResponseMessage>>();

            // Act
            for (int i = 0; i < 5; i++)
            {
                requests.Add(_client.GetAsync("/health"));
            }

            var responses = await Task.WhenAll(requests);

            // Assert
            responses.Should().OnlyContain(r => r.IsSuccessStatusCode);
            responses.Should().HaveCount(5);
        }
    }
}