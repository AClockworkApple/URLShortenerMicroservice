using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;
using URLShortener.Integration.Tests.Infrastructure;
using URLShortener.Shared.DTOs;
using URLShortener.UserService;

namespace URLShortener.Integration.Tests.UserService
{
    public class UserServiceIntegrationTests : IntegrationTestBase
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
        public async Task RegisterUser_WithValidData_ShouldCreateUser()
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
            result.Data.Name.Should().Be(request.Name);
            result.Data.Email.Should().Be(request.Email);
            result.Data.Id.Should().BeGreaterThan(0);
            result.Data.IsActive.Should().BeTrue();
        }

        [Fact]
        public async Task RegisterUser_WithDuplicateEmail_ShouldReturnConflict()
        {
            // Arrange
            var request = TestDataFactory.CreateValidUserRequest();
            await _client.PostAsJsonAsync("/api/users/register", request);

            // Act
            var response = await _client.PostAsJsonAsync("/api/users/register", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task RegisterUser_WithInvalidEmail_ShouldReturnBadRequest()
        {
            // Arrange
            var request = TestDataFactory.CreateUserRequestWithEmail("invalid-email");

            // Act
            var response = await _client.PostAsJsonAsync("/api/users/register", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task LoginUser_WithValidCredentials_ShouldReturnUser()
        {
            // Arrange
            var registerRequest = TestDataFactory.CreateValidUserRequest();
            await _client.PostAsJsonAsync("/api/users/register", registerRequest);

            var loginRequest = TestDataFactory.CreateValidLoginRequest(registerRequest.Email, registerRequest.Password);

            // Act
            var response = await _client.PostAsJsonAsync("/api/users/login", loginRequest);

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<UserResponse>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.Email.Should().Be(registerRequest.Email);
            result.Data.Name.Should().Be(registerRequest.Name);
        }

        [Fact]
        public async Task LoginUser_WithInvalidCredentials_ShouldReturnUnauthorized()
        {
            // Arrange
            var loginRequest = TestDataFactory.CreateValidLoginRequest("nonexistent@email.com", "wrongpassword");

            // Act
            var response = await _client.PostAsJsonAsync("/api/users/login", loginRequest);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task GetUser_WithValidId_ShouldReturnUser()
        {
            // Arrange
            var registerRequest = TestDataFactory.CreateValidUserRequest();
            var registerResponse = await _client.PostAsJsonAsync("/api/users/register", registerRequest);
            var registerResult = await DeserializeResponse<ApiResponse<UserResponse>>(registerResponse);

            // Act
            var response = await _client.GetAsync($"/api/users/{registerResult.Data.Id}");

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<UserResponse>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.Id.Should().Be(registerResult.Data.Id);
            result.Data.Email.Should().Be(registerRequest.Email);
        }

        [Fact]
        public async Task GetUser_WithInvalidId_ShouldReturnNotFound()
        {
            // Act
            var response = await _client.GetAsync("/api/users/99999");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task UpdateUser_WithValidData_ShouldUpdateUser()
        {
            // Arrange
            var registerRequest = TestDataFactory.CreateValidUserRequest();
            var registerResponse = await _client.PostAsJsonAsync("/api/users/register", registerRequest);
            var registerResult = await DeserializeResponse<ApiResponse<UserResponse>>(registerResponse);

            var updateRequest = new UpdateUserRequest
            {
                Name = "Updated Name",
                Email = TestDataFactory.GenerateValidEmail()
            };

            // Act
            var response = await _client.PutAsJsonAsync($"/api/users/{registerResult.Data.Id}", updateRequest);

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<UserResponse>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.Name.Should().Be(updateRequest.Name);
            result.Data.Email.Should().Be(updateRequest.Email);
        }

        [Fact]
        public async Task CheckEmailAvailability_WithAvailableEmail_ShouldReturnTrue()
        {
            // Arrange
            var email = TestDataFactory.GenerateValidEmail();

            // Act
            var response = await _client.GetAsync($"/api/users/check-email?email={email}");

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<bool>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().BeTrue();
        }

        [Fact]
        public async Task CheckEmailAvailability_WithTakenEmail_ShouldReturnFalse()
        {
            // Arrange
            var registerRequest = TestDataFactory.CreateValidUserRequest();
            await _client.PostAsJsonAsync("/api/users/register", registerRequest);

            // Act
            var response = await _client.GetAsync($"/api/users/check-email?email={registerRequest.Email}");

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<bool>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().BeFalse();
        }

        [Fact]
        public async Task GetUserByEmail_WithExistingEmail_ShouldReturnUser()
        {
            // Arrange
            var registerRequest = TestDataFactory.CreateValidUserRequest();
            await _client.PostAsJsonAsync("/api/users/register", registerRequest);

            // Act
            var response = await _client.GetAsync($"/api/users/by-email?email={registerRequest.Email}");

            // Assert
            AssertSuccessResponse(response);
            var result = await DeserializeResponse<ApiResponse<UserResponse>>(response);
            
            result.Should().NotBeNull();
            result.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.Email.Should().Be(registerRequest.Email);
        }

        [Fact]
        public async Task DeleteUser_WithValidId_ShouldDeactivateUser()
        {
            // Arrange
            var registerRequest = TestDataFactory.CreateValidUserRequest();
            var registerResponse = await _client.PostAsJsonAsync("/api/users/register", registerRequest);
            var registerResult = await DeserializeResponse<ApiResponse<UserResponse>>(registerResponse);

            // Act
            var response = await _client.DeleteAsync($"/api/users/{registerResult.Data.Id}");

            // Assert
            AssertSuccessResponse(response);

            // Verify user is deactivated
            var getResponse = await _client.GetAsync($"/api/users/{registerResult.Data.Id}");
            var getResult = await DeserializeResponse<ApiResponse<UserResponse>>(getResponse);
            getResult.Data.IsActive.Should().BeFalse();
        }

        [Theory]
        [InlineData("")]
        [InlineData("invalid-email")]
        [InlineData("@domain.com")]
        [InlineData("user@")]
        public async Task RegisterUser_WithInvalidEmailFormats_ShouldReturnBadRequest(string invalidEmail)
        {
            // Arrange
            var request = TestDataFactory.CreateUserRequestWithEmail(invalidEmail);

            // Act
            var response = await _client.PostAsJsonAsync("/api/users/register", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Theory]
        [InlineData("")]
        [InlineData("12345")]
        [InlineData("short")]
        public async Task RegisterUser_WithInvalidPasswords_ShouldReturnBadRequest(string invalidPassword)
        {
            // Arrange
            var request = TestDataFactory.CreateValidUserRequest();
            request.Password = invalidPassword;

            // Act
            var response = await _client.PostAsJsonAsync("/api/users/register", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
    }
}