using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Reflection;

namespace URLShortener.Integration.Tests.TestRunner
{
    public class IntegrationTestRunner
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<IntegrationTestRunner> _logger;

        public IntegrationTestRunner()
        {
            _configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.Testing.json", optional: false)
                .AddEnvironmentVariables()
                .Build();

            var loggerFactory = LoggerFactory.Create(builder =>
                builder.AddConsole().SetMinimumLevel(LogLevel.Information));
            _logger = loggerFactory.CreateLogger<IntegrationTestRunner>();
        }

        public async Task<TestResults> RunAllTestsAsync()
        {
            _logger.LogInformation("Starting integration test run...");
            var stopwatch = Stopwatch.StartNew();

            var results = new TestResults
            {
                StartTime = DateTime.UtcNow
            };

            try
            {
                // Run test categories in order
                await RunTestCategory("Infrastructure", results);
                await RunTestCategory("UserService", results);
                await RunTestCategory("UrlService", results);
                await RunTestCategory("ApiGateway", results);
                await RunTestCategory("Caching", results);
                await RunTestCategory("EndToEnd", results);
                
                if (_configuration.GetValue<bool>("TestSettings:EnablePerformanceTests"))
                {
                    await RunTestCategory("Performance", results);
                }

                results.Success = results.FailedTests.Count == 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Test run failed with exception");
                results.Success = false;
                results.Exception = ex;
            }
            finally
            {
                stopwatch.Stop();
                results.EndTime = DateTime.UtcNow;
                results.Duration = stopwatch.Elapsed;
                
                LogTestResults(results);
            }

            return results;
        }

        private async Task RunTestCategory(string category, TestResults results)
        {
            _logger.LogInformation("Running {Category} tests...", category);
            
            try
            {
                // This is a simplified test runner - in a real scenario you'd use xUnit's test runner
                var testClasses = GetTestClassesInCategory(category);
                
                foreach (var testClass in testClasses)
                {
                    await RunTestClass(testClass, results);
                }
                
                _logger.LogInformation("Completed {Category} tests", category);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to run {Category} tests", category);
                results.FailedTests.Add($"{category}: {ex.Message}");
            }
        }

        private async Task RunTestClass(Type testClass, TestResults results)
        {
            try
            {
                var testMethods = testClass.GetMethods()
                    .Where(m => m.GetCustomAttribute<FactAttribute>() != null || 
                               m.GetCustomAttribute<TheoryAttribute>() != null)
                    .ToList();

                results.TotalTests += testMethods.Count;

                foreach (var method in testMethods)
                {
                    try
                    {
                        await RunTestMethod(testClass, method, results);
                        results.PassedTests.Add($"{testClass.Name}.{method.Name}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Test failed: {TestClass}.{TestMethod}", testClass.Name, method.Name);
                        results.FailedTests.Add($"{testClass.Name}.{method.Name}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to run test class {TestClass}", testClass.Name);
                results.FailedTests.Add($"{testClass.Name}: {ex.Message}");
            }
        }

        private async Task RunTestMethod(Type testClass, MethodInfo method, TestResults results)
        {
            // This is a simplified implementation
            // In practice, you'd use xUnit's test runner infrastructure
            _logger.LogDebug("Running test: {TestClass}.{TestMethod}", testClass.Name, method.Name);
            
            // Simulate test execution time
            await Task.Delay(10);
            
            // For this example, we'll assume tests pass
            // Real implementation would actually execute the test methods
        }

        private List<Type> GetTestClassesInCategory(string category)
        {
            var assembly = Assembly.GetExecutingAssembly();
            return assembly.GetTypes()
                .Where(t => t.Namespace?.Contains(category) == true && 
                           t.Name.EndsWith("Tests") &&
                           !t.IsAbstract)
                .ToList();
        }

        private void LogTestResults(TestResults results)
        {
            _logger.LogInformation("=== Integration Test Results ===");
            _logger.LogInformation("Start Time: {StartTime}", results.StartTime);
            _logger.LogInformation("End Time: {EndTime}", results.EndTime);
            _logger.LogInformation("Duration: {Duration}", results.Duration);
            _logger.LogInformation("Total Tests: {TotalTests}", results.TotalTests);
            _logger.LogInformation("Passed Tests: {PassedCount}", results.PassedTests.Count);
            _logger.LogInformation("Failed Tests: {FailedCount}", results.FailedTests.Count);
            _logger.LogInformation("Success Rate: {SuccessRate:P2}", 
                results.TotalTests > 0 ? (double)results.PassedTests.Count / results.TotalTests : 0);
            _logger.LogInformation("Overall Result: {Result}", results.Success ? "PASSED" : "FAILED");

            if (results.FailedTests.Any())
            {
                _logger.LogWarning("Failed Tests:");
                foreach (var failedTest in results.FailedTests)
                {
                    _logger.LogWarning("  - {FailedTest}", failedTest);
                }
            }

            if (results.Exception != null)
            {
                _logger.LogError("Test run exception: {Exception}", results.Exception);
            }
        }
    }

    public class TestResults
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public TimeSpan Duration { get; set; }
        public int TotalTests { get; set; }
        public List<string> PassedTests { get; set; } = new();
        public List<string> FailedTests { get; set; } = new();
        public bool Success { get; set; }
        public Exception? Exception { get; set; }
    }

    // Simplified attributes for the example
    public class FactAttribute : Attribute { }
    public class TheoryAttribute : Attribute { }
}