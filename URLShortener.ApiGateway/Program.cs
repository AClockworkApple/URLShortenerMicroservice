using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using URLShortener.ApiGateway.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel to listen on port 5280 with HTTPS
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5280, o => o.UseHttps());
});

// Add configuration
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

// Add services
// Redis Configuration for API Gateway caching
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
    options.InstanceName = "URLShortener.ApiGateway";
});

// Redis Connection for advanced operations
builder.Services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(provider =>
{
    var configuration = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
    return StackExchange.Redis.ConnectionMultiplexer.Connect(configuration);
});

builder.Services.AddOcelot();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Add controllers for health checks
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add response caching
builder.Services.AddResponseCaching();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");

// Add response caching middleware
app.UseResponseCaching();

// Add custom caching middleware
app.UseMiddleware<CachingMiddleware>();

// Map controllers (for health checks and other endpoints)
app.MapControllers();

// Use Ocelot middleware (this should be last)
await app.UseOcelot();

app.Run();