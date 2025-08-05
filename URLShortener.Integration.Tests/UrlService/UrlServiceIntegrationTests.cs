using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;
using URLShortener.Integration.Tests.Infrastructure;
using URLShortener.Shared.DTOs;
using URLShortener.UrlService;

namespace URLShortener.Integration.Tests.UrlService
{
    public class UrlServiceIntegrationTests : IntegrationTestBase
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
        public async Task CreateShortUrl_WithValidData_ShouldCreateUrl()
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
            result.Data.Title.Should().Be(request.Title);
            result.Data.ShortCode.Should().NotBeNullOrEmpty();
            result.Data.ShortUrl.Should().Contain(result.Data.ShortCode);
            result.Data.IsActive.Should().BeTrue();
            result.Data.ClickCount.Should().Be(0);
        }

        [Fact]
        public async Task CreateShortUrl_WithCustomCode_ShouldUseCustomCode()
        {
            // Arrange
            var customCode = TestDataFactory.GenerateShortCode();
            var request = TestDataFactory.CreateUrlRequestWithCustomCode(customCode);

            // Act
            var response = await _client.PostAsJsonAsync("/api/urls", request);

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<UrlResponse>>(response);
            
            result.Should().NotBeNull();
            result.Data.ShortCode.Should().Be(customCode);
        }

        [Fact]
        public async Task CreateShortUrl_WithDuplicateCustomCode_ShouldReturnConflict()
        {
            // Arrange
            var customCode = TestDataFactory.GenerateShortCode();
            var request1 = TestDataFactory.CreateUrlRequestWithCustomCode(customCode);
            var request2 = TestDataFactory.CreateUrlRequestWithCustomCode(customCode);

            await _client.PostAsJsonAsync("/api/urls", request1);

            // Act
            var response = await _client.PostAsJsonAsync("/api/urls", request2);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task GetOriginalUrl_WithValidShortCode_ShouldReturnOriginalUrl()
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
        public async Task GetOriginalUrl_WithInvalidShortCode_ShouldReturnNotFound()
        {
            // Act
            var response = await _client.GetAsync("/nonexistent");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task GetUrlInfo_WithValidShortCode_ShouldReturnUrlInfo()
        {
            // Arrange
            var request = TestDataFactory.CreateValidUrlRequest();
            var createResponse = await _client.PostAsJsonAsync("/api/urls", request);
            var createResult = await DeserializeResponse<ApiResponse<UrlResponse>>(createResponse);

            // Act
            var response = await _client.GetAsync($"/api/urls/{createResult.Data.ShortCode}/info");

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<UrlResponse>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.OriginalUrl.Should().Be(request.OriginalUrl);
            result.Data.ShortCode.Should().Be(createResult.Data.ShortCode);
        }

        [Fact]
        public async Task CheckShortCodeAvailability_WithAvailableCode_ShouldReturnTrue()
        {
            // Arrange
            var shortCode = TestDataFactory.GenerateShortCode();

            // Act
            var response = await _client.GetAsync($"/api/urls/check/{shortCode}");

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<bool>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().BeTrue();
        }

        [Fact]
        public async Task CheckShortCodeAvailability_WithTakenCode_ShouldReturnFalse()
        {
            // Arrange
            var customCode = TestDataFactory.GenerateShortCode();
            var request = TestDataFactory.CreateUrlRequestWithCustomCode(customCode);
            await _client.PostAsJsonAsync("/api/urls", request);

            // Act
            var response = await _client.GetAsync($"/api/urls/check/{customCode}");

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<bool>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().BeFalse();
        }

        [Fact]
        public async Task UpdateUrl_WithValidData_ShouldUpdateUrl()
        {
            // Arrange
            var request = TestDataFactory.CreateValidUrlRequest();
            var createResponse = await _client.PostAsJsonAsync("/api/urls", request);
            var createResult = await DeserializeResponse<ApiResponse<UrlResponse>>(createResponse);

            var updateRequest = TestDataFactory.CreateValidUpdateUrlRequest();

            // Act
            var response = await _client.PutAsJsonAsync($"/api/urls/{createResult.Data.Id}", updateRequest);

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<UrlResponse>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.Title.Should().Be(updateRequest.Title);
            result.Data.ExpiresAt.Should().BeCloseTo(updateRequest.ExpiresAt!.Value, TimeSpan.FromSeconds(1));
        }

        [Fact]
        public async Task DeleteUrl_WithValidId_ShouldDeactivateUrl()
        {
            // Arrange
            var request = TestDataFactory.CreateValidUrlRequest();
            var createResponse = await _client.PostAsJsonAsync("/api/urls", request);
            var createResult = await DeserializeResponse<ApiResponse<UrlResponse>>(createResponse);

            // Act
            var response = await _client.DeleteAsync($"/api/urls/{createResult.Data.Id}");

            // Assert
            AssertSuccessResponse(response);

            // Verify URL is deactivated
            var getResponse = await _client.GetAsync($"/{createResult.Data.ShortCode}");
            getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task GetUserUrls_WithValidUserId_ShouldReturnUserUrls()
        {
            // Arrange
            const int userId = 1;
            var request1 = TestDataFactory.CreateValidUrlRequest(userId);
            var request2 = TestDataFactory.CreateValidUrlRequest(userId);
            var request3 = TestDataFactory.CreateValidUrlRequest(2); // Different user

            await _client.PostAsJsonAsync("/api/urls", request1);
            await _client.PostAsJsonAsync("/api/urls", request2);
            await _client.PostAsJsonAsync("/api/urls", request3);

            // Act
            var response = await _client.GetAsync($"/api/urls/user/{userId}");

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<List<UrlResponse>>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.Should().HaveCount(2);
            result.Data.Should().OnlyContain(url => url.UserId == userId);
        }

        [Fact]
        public async Task ClickTracking_ShouldIncrementClickCount()
        {
            // Arrange
            var request = TestDataFactory.CreateValidUrlRequest();
            var createResponse = await _client.PostAsJsonAsync("/api/urls", request);
            var createResult = await DeserializeResponse<ApiResponse<UrlResponse>>(createResponse);

            // Act - Click the URL multiple times
            await _client.GetAsync($"/{createResult.Data.ShortCode}");
            await _client.GetAsync($"/{createResult.Data.ShortCode}");
            await _client.GetAsync($"/{createResult.Data.ShortCode}");

            // Assert - Check click count
            var infoResponse = await _client.GetAsync($"/api/urls/{createResult.Data.ShortCode}/info");
            var infoResult = await DeserializeResponse<ApiResponse<UrlResponse>>(infoResponse);
            
            infoResult.Data.ClickCount.Should().Be(3);
            infoResult.Data.LastAccessedAt.Should().NotBeNull();
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-a-url")]
        [InlineData("ftp://invalid-protocol.com")]
        public async Task CreateShortUrl_WithInvalidUrls_ShouldReturnBadRequest(string invalidUrl)
        {
            // Arrange
            var request = TestDataFactory.CreateUrlRequestWithUrl(invalidUrl);

            // Act
            var response = await _client.PostAsJsonAsync("/api/urls", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task CreateShortUrl_WithExpiredDate_ShouldCreateButNotRedirect()
        {
            // Arrange
            var request = TestDataFactory.CreateValidUrlRequest();
            request.ExpiresAt = DateTime.UtcNow.AddDays(-1); // Expired

            var createResponse = await _client.PostAsJsonAsync("/api/urls", request);
            var createResult = await DeserializeResponse<ApiResponse<UrlResponse>>(createResponse);

            // Act
            var response = await _client.GetAsync($"/{createResult.Data.ShortCode}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
    }
}