using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;
using URLShortener.UrlService.Data;
using URLShortener.UserService.Data;
using Testcontainers.Redis;
using Testcontainers.MsSql;
using FluentAssertions;
using Bogus;

namespace URLShortener.Integration.Tests.Infrastructure
{
    public abstract class IntegrationTestBase : IAsyncLifetime
    {
        protected readonly RedisContainer _redisContainer;
        protected readonly MsSqlContainer _sqlContainer;
        protected readonly JsonSerializerOptions _jsonOptions;
        protected readonly Faker _faker;

        protected IntegrationTestBase()
        {
            _redisContainer = new RedisBuilder()
                .WithImage("redis:7-alpine")
                .WithPortBinding(6379, true)
                .Build();

            _sqlContainer = new MsSqlBuilder()
                .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
                .WithPassword("Test123!")
                .WithPortBinding(1433, true)
                .Build();

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            };

            _faker = new Faker();
        }

        public async Task InitializeAsync()
        {
            await _redisContainer.StartAsync();
            await _sqlContainer.StartAsync();
        }

        public async Task DisposeAsync()
        {
            await _redisContainer.DisposeAsync();
            await _sqlContainer.DisposeAsync();
        }

        protected string GetRedisConnectionString()
        {
            return _redisContainer.GetConnectionString();
        }

        protected string GetSqlConnectionString()
        {
            return _sqlContainer.GetConnectionString();
        }

        protected async Task<T> DeserializeResponse<T>(HttpResponseMessage response)
        {
            var content = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(content, _jsonOptions)!;
        }

        protected StringContent CreateJsonContent<T>(T obj)
        {
            var json = JsonSerializer.Serialize(obj, _jsonOptions);
            return new StringContent(json, Encoding.UTF8, "application/json");
        }

        protected void AssertSuccessResponse(HttpResponseMessage response)
        {
            response.IsSuccessStatusCode.Should().BeTrue(
                $"Expected success status code but got {response.StatusCode}. Content: {response.Content.ReadAsStringAsync().Result}");
        }
    }

    public class TestWebApplicationFactory<TProgram> : WebApplicationFactory<TProgram>, IAsyncLifetime
        where TProgram : class
    {
        private readonly string _redisConnectionString;
        private readonly string _sqlConnectionString;

        public TestWebApplicationFactory(string redisConnectionString, string sqlConnectionString)
        {
            _redisConnectionString = redisConnectionString;
            _sqlConnectionString = sqlConnectionString;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                // Remove existing database contexts
                services.RemoveAll(typeof(DbContextOptions<UrlDbContext>));
                services.RemoveAll(typeof(DbContextOptions<UserDbContext>));

                // Add test database contexts
                services.AddDbContext<UrlDbContext>(options =>
                    options.UseSqlServer(_sqlConnectionString));

                services.AddDbContext<UserDbContext>(options =>
                    options.UseSqlServer(_sqlConnectionString));

                // Configure Redis for testing
                services.AddStackExchangeRedisCache(options =>
                {
                    options.Configuration = _redisConnectionString;
                    options.InstanceName = "URLShortener.IntegrationTests";
                });

                // Configure logging for tests
                services.AddLogging(builder =>
                {
                    builder.ClearProviders();
                    builder.AddConsole();
                    builder.SetMinimumLevel(LogLevel.Warning);
                });
            });

            builder.UseEnvironment("Testing");
        }

        public async Task InitializeAsync()
        {
            // Initialize databases
            using var scope = Services.CreateScope();
            
            var urlContext = scope.ServiceProvider.GetRequiredService<UrlDbContext>();
            var userContext = scope.ServiceProvider.GetRequiredService<UserDbContext>();

            await urlContext.Database.EnsureCreatedAsync();
            await userContext.Database.EnsureCreatedAsync();
        }

        public new async Task DisposeAsync()
        {
            // Clean up databases
            using var scope = Services.CreateScope();
            
            var urlContext = scope.ServiceProvider.GetRequiredService<UrlDbContext>();
            var userContext = scope.ServiceProvider.GetRequiredService<UserDbContext>();

            await urlContext.Database.EnsureDeletedAsync();
            await userContext.Database.EnsureDeletedAsync();

            await base.DisposeAsync();
        }
    }
}