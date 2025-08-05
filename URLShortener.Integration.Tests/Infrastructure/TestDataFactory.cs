using Bogus;
using URLShortener.Shared.DTOs;

namespace URLShortener.Integration.Tests.Infrastructure
{
    public static class TestDataFactory
    {
        private static readonly Faker _faker = new Faker();

        public static CreateUserRequest CreateValidUserRequest()
        {
            return new CreateUserRequest
            {
                Name = _faker.Person.FullName,
                Email = _faker.Internet.Email(),
                Password = "Test123!"
            };
        }

        public static CreateUserRequest CreateUserRequestWithEmail(string email)
        {
            return new CreateUserRequest
            {
                Name = _faker.Person.FullName,
                Email = email,
                Password = "Test123!"
            };
        }

        public static LoginRequest CreateValidLoginRequest(string email, string password = "Test123!")
        {
            return new LoginRequest
            {
                Email = email,
                Password = password
            };
        }

        public static CreateUrlRequest CreateValidUrlRequest(int? userId = null)
        {
            return new CreateUrlRequest
            {
                OriginalUrl = _faker.Internet.Url(),
                Title = _faker.Lorem.Sentence(3),
                UserId = userId,
                ExpiresAt = _faker.Date.Future()
            };
        }

        public static CreateUrlRequest CreateUrlRequestWithCustomCode(string customCode, int? userId = null)
        {
            return new CreateUrlRequest
            {
                OriginalUrl = _faker.Internet.Url(),
                Title = _faker.Lorem.Sentence(3),
                CustomShortCode = customCode,
                UserId = userId
            };
        }

        public static CreateUrlRequest CreateUrlRequestWithUrl(string url, int? userId = null)
        {
            return new CreateUrlRequest
            {
                OriginalUrl = url,
                Title = _faker.Lorem.Sentence(3),
                UserId = userId
            };
        }

        public static UpdateUrlRequest CreateValidUpdateUrlRequest()
        {
            return new UpdateUrlRequest
            {
                Title = _faker.Lorem.Sentence(3),
                ExpiresAt = _faker.Date.Future()
            };
        }

        public static string GenerateValidUrl()
        {
            return _faker.Internet.Url();
        }

        public static string GenerateValidEmail()
        {
            return _faker.Internet.Email();
        }

        public static string GenerateShortCode()
        {
            return _faker.Random.AlphaNumeric(8);
        }

        public static string GenerateInvalidUrl()
        {
            return "not-a-valid-url";
        }

        public static string GenerateInvalidEmail()
        {
            return "not-an-email";
        }
    }
}