using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using URLShortener.Integration.Tests.Infrastructure;
using URLShortener.Shared.DTOs;
using URLShortener.ApiGateway;

namespace URLShortener.Integration.Tests.Performance
{
    public class PerformanceTests : IntegrationTestBase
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
        public async Task UrlRedirection_ShouldHandleHighThroughput()
        {
            // Arrange
            var urlRequest = TestDataFactory.CreateValidUrlRequest();
            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);

            const int concurrentRequests = 100;
            const int totalRequests = 1000;

            // Act
            var stopwatch = Stopwatch.StartNew();
            var tasks = new List<Task<HttpResponseMessage>>();

            for (int i = 0; i < totalRequests; i++)
            {
                tasks.Add(_client.GetAsync($"/{url.Data.ShortCode}"));
                
                // Limit concurrent requests
                if (tasks.Count >= concurrentRequests)
                {
                    await Task.WhenAll(tasks);
                    tasks.Clear();
                }
            }

            if (tasks.Any())
            {
                await Task.WhenAll(tasks);
            }

            stopwatch.Stop();

            // Assert
            var requestsPerSecond = totalRequests / stopwatch.Elapsed.TotalSeconds;
            
            // Should handle at least 100 requests per second
            requestsPerSecond.Should().BeGreaterThan(100);
            
            // Average response time should be under 100ms
            var averageResponseTime = stopwatch.Elapsed.TotalMilliseconds / totalRequests;
            averageResponseTime.Should().BeLessThan(100);
        }

        [Fact]
        public async Task CachedUrlRedirection_ShouldBeFasterThanUncached()
        {
            // Arrange
            var urlRequest = TestDataFactory.CreateValidUrlRequest();
            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);

            // Warm up the cache
            await _client.GetAsync($"/{url.Data.ShortCode}");

            const int iterations = 50;

            // Act - Measure cached performance
            var cachedStopwatch = Stopwatch.StartNew();
            for (int i = 0; i < iterations; i++)
            {
                var response = await _client.GetAsync($"/{url.Data.ShortCode}");
                response.StatusCode.Should().Be(HttpStatusCode.Redirect);
            }
            cachedStopwatch.Stop();

            // Create a new URL for uncached test
            var newUrlRequest = TestDataFactory.CreateValidUrlRequest();
            var newUrlResponse = await _client.PostAsJsonAsync("/api/urls", newUrlRequest);
            var newUrl = await DeserializeResponse<ApiResponse<UrlResponse>>(newUrlResponse);

            // Clear any potential cache
            await Task.Delay(100);

            // Act - Measure uncached performance (first access)
            var uncachedTimes = new List<long>();
            for (int i = 0; i < iterations; i++)
            {
                var tempUrlRequest = TestDataFactory.CreateValidUrlRequest();
                var tempUrlResponse = await _client.PostAsJsonAsync("/api/urls", tempUrlRequest);
                var tempUrl = await DeserializeResponse<ApiResponse<UrlResponse>>(tempUrlResponse);

                var sw = Stopwatch.StartNew();
                var response = await _client.GetAsync($"/{tempUrl.Data.ShortCode}");
                sw.Stop();
                
                response.StatusCode.Should().Be(HttpStatusCode.Redirect);
                uncachedTimes.Add(sw.ElapsedMilliseconds);
            }

            // Assert
            var averageCachedTime = cachedStopwatch.ElapsedMilliseconds / (double)iterations;
            var averageUncachedTime = uncachedTimes.Average();

            // Cached requests should be significantly faster
            averageCachedTime.Should().BeLessThan(averageUncachedTime * 0.5);
        }

        [Fact]
        public async Task BulkUrlCreation_ShouldHandleHighVolume()
        {
            // Arrange
            const int urlCount = 500;
            var tasks = new List<Task<HttpResponseMessage>>();

            // Act
            var stopwatch = Stopwatch.StartNew();

            for (int i = 0; i < urlCount; i++)
            {
                var request = TestDataFactory.CreateValidUrlRequest();
                tasks.Add(_client.PostAsJsonAsync("/api/urls", request));
            }

            var responses = await Task.WhenAll(tasks);
            stopwatch.Stop();

            // Assert
            responses.Should().OnlyContain(r => r.IsSuccessStatusCode);
            
            var urlsPerSecond = urlCount / stopwatch.Elapsed.TotalSeconds;
            urlsPerSecond.Should().BeGreaterThan(50); // Should create at least 50 URLs per second
            
            var averageCreationTime = stopwatch.Elapsed.TotalMilliseconds / urlCount;
            averageCreationTime.Should().BeLessThan(200); // Average creation time under 200ms
        }

        [Fact]
        public async Task UserRegistration_ShouldHandleConcurrentUsers()
        {
            // Arrange
            const int userCount = 100;
            var tasks = new List<Task<HttpResponseMessage>>();

            // Act
            var stopwatch = Stopwatch.StartNew();

            for (int i = 0; i < userCount; i++)
            {
                var request = TestDataFactory.CreateValidUserRequest();
                tasks.Add(_client.PostAsJsonAsync("/api/users/register", request));
            }

            var responses = await Task.WhenAll(tasks);
            stopwatch.Stop();

            // Assert
            responses.Should().OnlyContain(r => r.IsSuccessStatusCode);
            
            var registrationsPerSecond = userCount / stopwatch.Elapsed.TotalSeconds;
            registrationsPerSecond.Should().BeGreaterThan(20); // Should register at least 20 users per second
        }

        [Fact]
        public async Task DatabaseConnections_ShouldHandleConnectionPooling()
        {
            // Arrange
            const int concurrentRequests = 50;
            var tasks = new List<Task<HttpResponseMessage>>();

            // Act - Create many concurrent database operations
            for (int i = 0; i < concurrentRequests; i++)
            {
                var userRequest = TestDataFactory.CreateValidUserRequest();
                var urlRequest = TestDataFactory.CreateValidUrlRequest();

                tasks.Add(_client.PostAsJsonAsync("/api/users/register", userRequest));
                tasks.Add(_client.PostAsJsonAsync("/api/urls", urlRequest));
            }

            var responses = await Task.WhenAll(tasks);

            // Assert
            responses.Should().OnlyContain(r => r.IsSuccessStatusCode);
        }

        [Fact]
        public async Task MemoryUsage_ShouldRemainStableUnderLoad()
        {
            // Arrange
            var initialMemory = GC.GetTotalMemory(true);

            // Act - Generate load
            for (int batch = 0; batch < 10; batch++)
            {
                var tasks = new List<Task<HttpResponseMessage>>();
                
                for (int i = 0; i < 50; i++)
                {
                    var request = TestDataFactory.CreateValidUrlRequest();
                    tasks.Add(_client.PostAsJsonAsync("/api/urls", request));
                }

                await Task.WhenAll(tasks);
                
                // Force garbage collection between batches
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }

            var finalMemory = GC.GetTotalMemory(true);

            // Assert
            var memoryIncrease = finalMemory - initialMemory;
            var memoryIncreasePercentage = (double)memoryIncrease / initialMemory * 100;

            // Memory increase should be reasonable (less than 50% increase)
            memoryIncreasePercentage.Should().BeLessThan(50);
        }

        [Fact]
        public async Task ResponseTimes_ShouldMeetSLARequirements()
        {
            // Arrange
            var urlRequest = TestDataFactory.CreateValidUrlRequest();
            var urlResponse = await _client.PostAsJsonAsync("/api/urls", urlRequest);
            var url = await DeserializeResponse<ApiResponse<UrlResponse>>(urlResponse);

            const int measurements = 100;
            var responseTimes = new List<long>();

            // Act - Measure response times
            for (int i = 0; i < measurements; i++)
            {
                var stopwatch = Stopwatch.StartNew();
                var response = await _client.GetAsync($"/{url.Data.ShortCode}");
                stopwatch.Stop();

                response.StatusCode.Should().Be(HttpStatusCode.Redirect);
                responseTimes.Add(stopwatch.ElapsedMilliseconds);
            }

            // Assert SLA requirements
            var averageResponseTime = responseTimes.Average();
            var p95ResponseTime = responseTimes.OrderBy(x => x).Skip((int)(measurements * 0.95)).First();
            var p99ResponseTime = responseTimes.OrderBy(x => x).Skip((int)(measurements * 0.99)).First();

            // SLA Requirements
            averageResponseTime.Should().BeLessThan(50, "Average response time should be under 50ms");
            p95ResponseTime.Should().BeLessThan(100, "95th percentile should be under 100ms");
            p99ResponseTime.Should().BeLessThan(200, "99th percentile should be under 200ms");
        }

        [Fact]
        public async Task LoadTest_ShouldHandleRealisticTraffic()
        {
            // Arrange - Create some URLs first
            var urls = new List<UrlResponse>();
            for (int i = 0; i < 10; i++)
            {
                var request = TestDataFactory.CreateValidUrlRequest();
                var response = await _client.PostAsJsonAsync("/api/urls", request);
                var url = await DeserializeResponse<ApiResponse<UrlResponse>>(response);
                urls.Add(url.Data);
            }

            // Simulate realistic traffic pattern
            const int totalRequests = 1000;
            const int concurrentUsers = 20;
            var semaphore = new SemaphoreSlim(concurrentUsers);
            var tasks = new List<Task>();

            var stopwatch = Stopwatch.StartNew();

            // Act
            for (int i = 0; i < totalRequests; i++)
            {
                tasks.Add(Task.Run(async () =>
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        // 80% redirections, 15% URL creation, 5% info requests
                        var random = new Random();
                        var operation = random.NextDouble();

                        if (operation < 0.8 && urls.Any())
                        {
                            // Redirection
                            var randomUrl = urls[random.Next(urls.Count)];
                            await _client.GetAsync($"/{randomUrl.ShortCode}");
                        }
                        else if (operation < 0.95)
                        {
                            // URL creation
                            var request = TestDataFactory.CreateValidUrlRequest();
                            var response = await _client.PostAsJsonAsync("/api/urls", request);
                            if (response.IsSuccessStatusCode)
                            {
                                var newUrl = await DeserializeResponse<ApiResponse<UrlResponse>>(response);
                                lock (urls)
                                {
                                    urls.Add(newUrl.Data);
                                }
                            }
                        }
                        else
                        {
                            // Info request
                            if (urls.Any())
                            {
                                var randomUrl = urls[random.Next(urls.Count)];
                                await _client.GetAsync($"/api/urls/{randomUrl.ShortCode}/info");
                            }
                        }
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }));
            }

            await Task.WhenAll(tasks);
            stopwatch.Stop();

            // Assert
            var requestsPerSecond = totalRequests / stopwatch.Elapsed.TotalSeconds;
            requestsPerSecond.Should().BeGreaterThan(100, "Should handle at least 100 requests per second under realistic load");
        }
    }
}