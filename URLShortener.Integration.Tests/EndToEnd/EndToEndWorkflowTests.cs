using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;
using URLShortener.Integration.Tests.Infrastructure;
using URLShortener.Shared.DTOs;
using URLShortener.ApiGateway;

namespace URLShortener.Integration.Tests.EndToEnd
{
    public class EndToEndWorkflowTests : IntegrationTestBase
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
        public async Task CompleteUserJourney_RegisterLoginCreateUrlsManage_ShouldWorkEndToEnd()
        {
            // Step 1: Register a new user
            var registerRequest = TestDataFactory.CreateValidUserRequest();
            var registerResponse = await _client.PostAsJsonAsync("/api/users/register", registerRequest);
            
            AssertSuccessResponse(registerResponse);
            var user = await DeserializeResponse<ApiResponse<UserResponse>>(registerResponse);
            user.Data.Email.Should().Be(registerRequest.Email);

            // Step 2: Login with the user
            var loginRequest = TestDataFactory.CreateValidLoginRequest(registerRequest.Email, registerRequest.Password);
            var loginResponse = await _client.PostAsJsonAsync("/api/users/login", loginRequest);
            
            AssertSuccessResponse(loginResponse);
            var loginResult = await DeserializeResponse<ApiResponse<UserResponse>>(loginResponse);
            loginResult.Data.Id.Should().Be(user.Data.Id);

            // Step 3: Create multiple URLs for the user
            var url1Request = TestDataFactory.CreateValidUrlRequest(user.Data.Id);
            var url2Request = TestDataFactory.CreateValidUrlRequest(user.Data.Id);
            var url3Request = TestDataFactory.CreateUrlRequestWithCustomCode("custom123", user.Data.Id);

            var url1Response = await _client.PostAsJsonAsync("/api/urls", url1Request);
            var url2Response = await _client.PostAsJsonAsync("/api/urls", url2Request);
            var url3Response = await _client.PostAsJsonAsync("/api/urls", url3Request);

            AssertSuccessResponse(url1Response);
            AssertSuccessResponse(url2Response);
            AssertSuccessResponse(url3Response);

            var url1 = await DeserializeResponse<ApiResponse<UrlResponse>>(url1Response);
            var url2 = await DeserializeResponse<ApiResponse<UrlResponse>>(url2Response);
            var url3 = await DeserializeResponse<ApiResponse<UrlResponse>>(url3Response);

            url3.Data.ShortCode.Should().Be("custom123");

            // Step 4: Get user's URLs
            var userUrlsResponse = await _client.GetAsync($"/api/urls/user/{user.Data.Id}");
            AssertSuccessResponse(userUrlsResponse);
            
            var userUrls = await DeserializeResponse<ApiResponse<List<UrlResponse>>>(userUrlsResponse);
            userUrls.Data.Should().HaveCount(3);
            userUrls.Data.Should().OnlyContain(u => u.UserId == user.Data.Id);

            // Step 5: Test URL redirections and click tracking
            var redirect1 = await _client.GetAsync($"/{url1.Data.ShortCode}");
            var redirect2 = await _client.GetAsync($"/{url2.Data.ShortCode}");
            var redirect3 = await _client.GetAsync($"/{url3.Data.ShortCode}");

            redirect1.StatusCode.Should().Be(HttpStatusCode.Redirect);
            redirect2.StatusCode.Should().Be(HttpStatusCode.Redirect);
            redirect3.StatusCode.Should().Be(HttpStatusCode.Redirect);

            redirect1.Headers.Location?.ToString().Should().Be(url1Request.OriginalUrl);
            redirect2.Headers.Location?.ToString().Should().Be(url2Request.OriginalUrl);
            redirect3.Headers.Location?.ToString().Should().Be(url3Request.OriginalUrl);

            // Step 6: Verify click tracking
            await Task.Delay(100); // Allow time for background click counting
            
            var url1InfoResponse = await _client.GetAsync($"/api/urls/{url1.Data.ShortCode}/info");
            var url1Info = await DeserializeResponse<ApiResponse<UrlResponse>>(url1InfoResponse);
            url1Info.Data.ClickCount.Should().BeGreaterThan(0);

            // Step 7: Update a URL
            var updateRequest = TestDataFactory.CreateValidUpdateUrlRequest();
            var updateResponse = await _client.PutAsJsonAsync($"/api/urls/{url1.Data.Id}", updateRequest);
            
            AssertSuccessResponse(updateResponse);
            var updatedUrl = await DeserializeResponse<ApiResponse<UrlResponse>>(updateResponse);
            updatedUrl.Data.Title.Should().Be(updateRequest.Title);

            // Step 8: Delete a URL
            var deleteResponse = await _client.DeleteAsync($"/api/urls/{url2.Data.Id}");
            AssertSuccessResponse(deleteResponse);

            // Verify URL is no longer accessible
            var deletedUrlRedirect = await _client.GetAsync($"/{url2.Data.ShortCode}");
            deletedUrlRedirect.StatusCode.Should().Be(HttpStatusCode.NotFound);

            // Step 9: Verify user URLs list is updated
            var finalUserUrlsResponse = await _client.GetAsync($"/api/urls/user/{user.Data.Id}");
            var finalUserUrls = await DeserializeResponse<ApiResponse<List<UrlResponse>>>(finalUserUrlsResponse);
            finalUserUrls.Data.Should().HaveCount(2); // One deleted
            finalUserUrls.Data.Should().NotContain(u => u.Id == url2.Data.Id);

            // Step 10: Update user profile
            var userUpdateRequest = new UpdateUserRequest
            {
                Name = "Updated Name",
                Email = TestDataFactory.GenerateValidEmail()
            };

            var userUpdateResponse = await _client.PutAsJsonAsync($"/api/users/{user.Data.Id}", userUpdateRequest);
            AssertSuccessResponse(userUpdateResponse);
            
            var updatedUser = await DeserializeResponse<ApiResponse<UserResponse>>(userUpdateResponse);
            updatedUser.Data.Name.Should().Be(userUpdateRequest.Name);
            updatedUser.Data.Email.Should().Be(userUpdateRequest.Email);
        }

        [Fact]
        public async Task AnonymousUserJourney_CreateAndUseUrls_ShouldWork()
        {
            // Step 1: Create URL without user account
            var urlRequest = TestDataFactory.CreateValidUrlRequest();
            urlRequest.UserId = null;

            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            AssertSuccessResponse(urlResponse);
            
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);
            url.Data.UserId.Should().BeNull();

            // Step 2: Use the URL
            var redirectResponse = await _client.GetAsync($"/{url.Data.ShortCode}");
            redirectResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
            redirectResponse.Headers.Location?.ToString().Should().Be(urlRequest.OriginalUrl);

            // Step 3: Get URL info
            var infoResponse = await _client.GetAsync($"/api/urls/{url.Data.ShortCode}/info");
            AssertSuccessResponse(infoResponse);
            
            var urlInfo = await DeserializeResponse<ApiResponse<UrlResponse>>(infoResponse);
            urlInfo.Data.ClickCount.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task BulkUrlOperations_ShouldHandleMultipleUrls()
        {
            // Step 1: Register user
            var registerRequest = TestDataFactory.CreateValidUserRequest();
            var registerResponse = await _client.PostAsJsonAsync("/api/users/register", registerRequest);
            var user = await DeserializeResponse<ApiResponse<UserResponse>>(registerResponse);

            // Step 2: Create multiple URLs concurrently
            var urlTasks = new List<Task<HttpResponseMessage>>();
            for (int i = 0; i < 10; i++)
            {
                var request = TestDataFactory.CreateValidUrlRequest(user.Data.Id);
                urlTasks.Add(_client.PostAsJsonAsync("/api/urls", request));
            }

            var responses = await Task.WhenAll(urlTasks);
            responses.Should().OnlyContain(r => r.IsSuccessStatusCode);

            // Step 3: Verify all URLs were created
            var userUrlsResponse = await _client.GetAsync($"/api/urls/user/{user.Data.Id}");
            var userUrls = await DeserializeResponse<ApiResponse<List<UrlResponse>>>(userUrlsResponse);
            userUrls.Data.Should().HaveCount(10);

            // Step 4: Test concurrent access to URLs
            var urls = userUrls.Data;
            var redirectTasks = urls.Select(url => _client.GetAsync($"/{url.ShortCode}")).ToList();
            
            var redirectResponses = await Task.WhenAll(redirectTasks);
            redirectResponses.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.Redirect);
        }

        [Fact]
        public async Task ErrorHandlingWorkflow_ShouldHandleErrorsGracefully()
        {
            // Test 1: Invalid user registration
            var invalidUserRequest = TestDataFactory.CreateUserRequestWithEmail("invalid-email");
            var invalidUserResponse = await _client.PostAsJsonAsync("/api/users/register", invalidUserRequest);
            invalidUserResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // Test 2: Login with non-existent user
            var invalidLoginRequest = TestDataFactory.CreateValidLoginRequest("nonexistent@email.com");
            var invalidLoginResponse = await _client.PostAsJsonAsync("/api/users/login", invalidLoginRequest);
            invalidLoginResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

            // Test 3: Create URL with invalid data
            var invalidUrlRequest = TestDataFactory.CreateUrlRequestWithUrl("not-a-url");
            var invalidUrlResponse = await _client.PostAsJsonAsync("/api/urls", invalidUrlRequest);
            invalidUrlResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // Test 4: Access non-existent URL
            var nonExistentUrlResponse = await _client.GetAsync("/nonexistent");
            nonExistentUrlResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);

            // Test 5: Update non-existent URL
            var updateRequest = TestDataFactory.CreateValidUpdateUrlRequest();
            var updateNonExistentResponse = await _client.PutAsJsonAsync("/api/urls/99999", updateRequest);
            updateNonExistentResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task CachingWorkflow_ShouldImprovePerformance()
        {
            // Step 1: Create a URL
            var urlRequest = TestDataFactory.CreateValidUrlRequest();
            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);

            // Step 2: First access (cache miss)
            var firstAccessTime = DateTime.UtcNow;
            var firstRedirect = await _client.GetAsync($"/{url.Data.ShortCode}");
            var firstAccessDuration = DateTime.UtcNow - firstAccessTime;

            // Step 3: Second access (cache hit)
            var secondAccessTime = DateTime.UtcNow;
            var secondRedirect = await _client.GetAsync($"/{url.Data.ShortCode}");
            var secondAccessDuration = DateTime.UtcNow - secondAccessTime;

            // Assert
            firstRedirect.StatusCode.Should().Be(HttpStatusCode.Redirect);
            secondRedirect.StatusCode.Should().Be(HttpStatusCode.Redirect);
            
            // Second access should be faster due to caching
            secondAccessDuration.Should().BeLessThanOrEqualTo(firstAccessDuration);
        }

        [Fact]
        public async Task DataConsistency_ShouldMaintainConsistencyAcrossServices()
        {
            // Step 1: Register user
            var registerRequest = TestDataFactory.CreateValidUserRequest();
            var registerResponse = await _client.PostAsJsonAsync("/api/users/register", registerRequest);
            var user = await DeserializeResponse<ApiResponse<UserResponse>>(registerResponse);

            // Step 2: Create URL for user
            var urlRequest = TestDataFactory.CreateValidUrlRequest(user.Data.Id);
            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);

            // Step 3: Verify URL is associated with user
            var userUrlsResponse = await _client.GetAsync($"/api/urls/user/{user.Data.Id}");
            var userUrls = await DeserializeResponse<ApiResponse<List<UrlResponse>>>(userUrlsResponse);
            
            userUrls.Data.Should().Contain(u => u.Id == url.Data.Id);
            userUrls.Data.First(u => u.Id == url.Data.Id).UserId.Should().Be(user.Data.Id);

            // Step 4: Delete user
            var deleteUserResponse = await _client.DeleteAsync($"/api/users/{user.Data.Id}");
            AssertSuccessResponse(deleteUserResponse);

            // Step 5: Verify user URLs are still accessible but user is deactivated
            var urlInfoResponse = await _client.GetAsync($"/api/urls/{url.Data.ShortCode}/info");
            AssertSuccessResponse(urlInfoResponse);

            var getUserResponse = await _client.GetAsync($"/api/users/{user.Data.Id}");
            var deactivatedUser = await DeserializeResponse<ApiResponse<UserResponse>>(getUserResponse);
            deactivatedUser.Data.IsActive.Should().BeFalse();
        }
    }
}