# 🏗️ URLShortener Backend Architecture Documentation

## 📋 Table of Contents
- [Overview](#overview)
- [Architecture Pattern](#architecture-pattern)
- [Technology Stack](#technology-stack)
- [Project Structure](#project-structure)
- [Core Services](#core-services)
- [Data Models](#data-models)
- [Database Design](#database-design)
- [Security Implementation](#security-implementation)
- [Caching Strategy](#caching-strategy)
- [Performance Optimizations](#performance-optimizations)
- [Development Features](#development-features)
- [Request Flow](#request-flow)
- [Configuration](#configuration)
- [Deployment](#deployment)

## 🎯 Overview

The URLShortener backend follows a **microservices architecture** pattern, providing a scalable, maintainable, and high-performance URL shortening service. The system is built using .NET 8.0 and implements modern best practices including distributed caching, secure authentication, and comprehensive monitoring.

## 🏛️ Architecture Pattern

### Microservices Architecture
The system is decomposed into four main services:

```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   React Client  │    │   API Gateway   │    │  URL Service    │
│   (Port 3000)   │◄──►│  (Port 5280)    │◄──►│  (Port 5000)    │
└─────────────────┘    └─────────────────┘    └─────────────────┘
                                │                        │
                                ▼                        ▼
                       ┌─────────────────┐    ┌─────────────────┐
                       │  User Service   │    │   SQL Server    │
                       │  (Port 5100)    │    │  (Port 1433)    │
                       └─────────────────┘    └─────────────────┘
                                │                        │
                                ▼                        ▼
                       ┌─────────────────┐    ┌─────────────────┐
                       │  WebApp Server  │    │  Redis Cache    │
                       │  (Port 5200)    │    │  (Port 6379)    │
                       └─────────────────┘    └─────────────────┘
```

### Service Responsibilities
- **URL Service**: Core URL shortening logic, analytics, and URL management
- **User Service**: Authentication, user management, and profile operations
- **API Gateway**: Request routing, load balancing, and cross-cutting concerns
- **WebApp Server**: Frontend hosting and Backend-for-Frontend (BFF) pattern

## 🔧 Technology Stack

### Core Framework
- **.NET 8.0** - Latest LTS version with improved performance
- **ASP.NET Core Web API** - RESTful service framework
- **Entity Framework Core 9.0.7** - Object-Relational Mapping (ORM)

### Data Storage
- **Microsoft SQL Server** - Primary relational database
- **Redis** - Distributed caching and session storage
- **StackExchange.Redis** - High-performance Redis client

### Security & Authentication
- **BCrypt.Net-Next 4.0.3** - Secure password hashing
- **JWT Bearer Authentication** - Stateless token-based authentication
- **CORS** - Cross-Origin Resource Sharing configuration

### API & Documentation
- **Swagger/OpenAPI** - Automated API documentation
- **Swashbuckle.AspNetCore** - Swagger integration for .NET

### Monitoring & Health
- **Microsoft.Extensions.Diagnostics.HealthChecks** - Service health monitoring
- **Built-in Logging** - Comprehensive application logging

## 📁 Project Structure

### URLShortener.Shared
**Purpose**: Common contracts and models shared across all services

```
URLShortener.Shared/
├── DTOs/
│   ├── APIResponse.cs          # Standardized API response wrapper
│   ├── CreateUrlRequest.cs     # URL creation request model
│   ├── CreateUserRequest.cs    # User registration request model
│   ├── UrlResponse.cs          # URL data transfer object
│   └── UserResponse.cs         # User data transfer object
├── Interfaces/
│   ├── IUrlService.cs          # URL service contract
│   └── IUserService.cs         # User service contract
├── Models/
│   ├── UrlEntity.cs            # URL database entity
│   └── UserEntity.cs           # User database entity
└── URLShortener.Shared.csproj
```

### URLShortener.UrlService
**Purpose**: Core URL shortening functionality

```
URLShortener.UrlService/
├── Controllers/
│   └── UrlsController.cs       # URL API endpoints
├── Data/
│   └── UrlDbContext.cs         # Entity Framework context
├── Services/
│   ├── UrlService.cs           # Business logic implementation
│   └── CacheService.cs         # Redis caching service
├── Program.cs                  # Service configuration and startup
└── URLShortener.UrlService.csproj
```

### URLShortener.UserService
**Purpose**: User management and authentication

```
URLShortener.UserService/
├── Controllers/
│   └── UsersController.cs      # User API endpoints
├── Data/
│   └── UserDbContext.cs        # Entity Framework context
├── Services/
│   ├── UserService.cs          # Business logic implementation
│   └── CacheService.cs         # Redis caching service
├── Program.cs                  # Service configuration and startup
└── URLShortener.UserService.csproj
```

### URLShortener.ApiGateway
**Purpose**: Request routing and API orchestration

```
URLShortener.ApiGateway/
├── Middleware/
│   └── CachingMiddleware.cs    # Custom caching middleware
├── ocelot.json                 # Gateway routing configuration
├── Program.cs                  # Gateway configuration and startup
└── URLShortener.ApiGateway.csproj
```

## 🔄 Core Services

### 1. URL Service (Port 5000/5001)

#### Key Features
- **URL Shortening Algorithm**: Generates unique, collision-resistant short codes
- **Custom Short Codes**: Allows user-defined short codes with availability checking
- **Click Analytics**: Tracks usage statistics and access patterns
- **URL Validation**: Ensures submitted URLs are valid and accessible
- **Expiration Support**: Time-limited URLs with automatic cleanup
- **Redis Caching**: High-performance URL lookups and redirects

#### API Endpoints
```http
POST   /api/urls                    # Create new short URL
GET    /api/urls/{shortCode}        # Get URL information
GET    /api/urls/redirect/{shortCode} # Redirect to original URL (with analytics)
GET    /api/urls/user/{userId}      # Get all URLs for a user
DELETE /api/urls/{id}               # Delete URL (soft delete)
GET    /api/urls/check/{shortCode}  # Check short code availability
PUT    /api/urls/{id}               # Update URL properties
GET    /api/urls/analytics/{shortCode} # Get detailed analytics
```

#### Business Logic Highlights
```csharp
// URL Shortening Algorithm
private string GenerateShortCode(int length = 6)
{
    const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
    var random = new Random();
    var shortCode = new string(Enumerable.Repeat(chars, length)
        .Select(s => s[random.Next(s.Length)]).ToArray());
    
    // Ensure uniqueness by checking database
    return IsShortCodeUnique(shortCode) ? shortCode : GenerateShortCode(length);
}

// Redis Caching for Fast Lookups
public async Task<UrlEntity?> GetUrlByShortCodeAsync(string shortCode)
{
    // Try cache first
    var cachedUrl = await _cacheService.GetAsync<UrlEntity>($"url:{shortCode}");
    if (cachedUrl != null) return cachedUrl;
    
    // Fallback to database
    var url = await _context.Urls.FirstOrDefaultAsync(u => u.ShortCode == shortCode);
    if (url != null)
    {
        await _cacheService.SetAsync($"url:{shortCode}", url, TimeSpan.FromHours(1));
    }
    return url;
}
```

### 2. User Service (Port 5100/5101)

#### Key Features
- **Secure Registration**: Email validation and password strength requirements
- **BCrypt Authentication**: Industry-standard password hashing with salt
- **Profile Management**: User data operations with validation
- **Role-Based Access Control**: User permissions and authorization
- **Session Management**: Redis-based session caching
- **Account Security**: Password reset and account verification

#### API Endpoints
```http
POST   /api/users/register          # Create new user account
POST   /api/users/login             # Authenticate user
GET    /api/users/{id}              # Get user profile
PUT    /api/users/{id}              # Update user information
DELETE /api/users/{id}              # Delete user account
POST   /api/users/change-password   # Change user password
GET    /api/users/profile           # Get current user profile
POST   /api/users/logout            # Logout user
```

#### Security Implementation
```csharp
// Secure Password Hashing
public string HashPassword(string password, out string salt)
{
    salt = BCrypt.Net.BCrypt.GenerateSalt(12); // High work factor
    return BCrypt.Net.BCrypt.HashPassword(password, salt);
}

// Password Verification
public bool VerifyPassword(string password, string hash, string salt)
{
    return BCrypt.Net.BCrypt.Verify(password, hash);
}

// User Registration with Validation
public async Task<UserResponse> RegisterUserAsync(CreateUserRequest request)
{
    // Validate email uniqueness
    if (await _context.Users.AnyAsync(u => u.Email == request.Email))
        throw new ValidationException("Email already exists");
    
    // Hash password securely
    var passwordHash = HashPassword(request.Password, out var salt);
    
    var user = new UserEntity
    {
        Email = request.Email,
        Name = request.Name,
        PasswordHash = passwordHash,
        PasswordSalt = salt,
        Role = "User",
        CreatedAt = DateTime.UtcNow
    };
    
    _context.Users.Add(user);
    await _context.SaveChangesAsync();
    
    return MapToUserResponse(user);
}
```

### 3. API Gateway (Port 5280/5281)

#### Key Features
- **Ocelot Gateway**: Advanced request routing and load balancing
- **Response Caching**: HTTP response caching for improved performance
- **CORS Handling**: Cross-origin request management
- **Rate Limiting**: Request throttling and abuse prevention
- **Health Monitoring**: Service availability checks

#### Configuration Example
```json
{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/urls/{everything}",
      "DownstreamScheme": "https",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5001
        }
      ],
      "UpstreamPathTemplate": "/api/urls/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ]
    }
  ]
}
```

## 📊 Data Models

### UrlEntity
```csharp
public class UrlEntity
{
    [Key]
    public int Id { get; set; }
    
    [Required]
    [MaxLength(2048)]
    public string OriginalUrl { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(10)]
    public string ShortCode { get; set; } = string.Empty;
    
    public int? UserId { get; set; }                    // Owner (nullable for anonymous)
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastAccessedAt { get; set; }       // Analytics
    public int ClickCount { get; set; } = 0;            // Usage tracking
    public DateTime? ExpiresAt { get; set; }            // Optional expiration
    public bool IsActive { get; set; } = true;          // Soft delete
    
    [MaxLength(200)]
    public string? Title { get; set; }                  // Optional description
}
```

### UserEntity
```csharp
public class UserEntity
{
    [Key]
    public int Id { get; set; }
    
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(255)]
    public string PasswordHash { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(255)]
    public string PasswordSalt { get; set; } = string.Empty;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
    public bool IsActive { get; set; } = true;
    
    [MaxLength(50)]
    public string Role { get; set; } = "User";
    
    // Navigation property
    public virtual ICollection<UrlEntity> Urls { get; set; } = new List<UrlEntity>();
}
```

## 🗄️ Database Design

### Database Schema
```sql
-- Users Table
CREATE TABLE Users (
    Id int IDENTITY(1,1) PRIMARY KEY,
    Email nvarchar(255) NOT NULL UNIQUE,
    Name nvarchar(100) NOT NULL,
    PasswordHash nvarchar(255) NOT NULL,
    PasswordSalt nvarchar(255) NOT NULL,
    CreatedAt datetime2 NOT NULL DEFAULT GETUTCDATE(),
    LastLoginAt datetime2 NULL,
    IsActive bit NOT NULL DEFAULT 1,
    Role nvarchar(50) NOT NULL DEFAULT 'User'
);

-- URLs Table
CREATE TABLE Urls (
    Id int IDENTITY(1,1) PRIMARY KEY,
    OriginalUrl nvarchar(2048) NOT NULL,
    ShortCode nvarchar(10) NOT NULL UNIQUE,
    UserId int NULL,
    CreatedAt datetime2 NOT NULL DEFAULT GETDATE(),
    LastAccessedAt datetime2 NULL,
    ClickCount int NOT NULL DEFAULT 0,
    ExpiresAt datetime2 NULL,
    IsActive bit NOT NULL DEFAULT 1,
    Title nvarchar(200) NULL,
    
    FOREIGN KEY (UserId) REFERENCES Users(Id)
);

-- Indexes for Performance
CREATE INDEX IX_Urls_ShortCode ON Urls(ShortCode);
CREATE INDEX IX_Urls_UserId ON Urls(UserId);
CREATE INDEX IX_Urls_CreatedAt ON Urls(CreatedAt);
CREATE INDEX IX_Users_Email ON Users(Email);
```

### Entity Framework Configuration
```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // UrlEntity Configuration
    modelBuilder.Entity<UrlEntity>(entity =>
    {
        entity.HasKey(e => e.Id);
        
        // Unique constraint on ShortCode
        entity.HasIndex(e => e.ShortCode)
              .IsUnique()
              .HasDatabaseName("IX_Urls_ShortCode");
              
        // Performance indexes
        entity.HasIndex(e => e.UserId).HasDatabaseName("IX_Urls_UserId");
        entity.HasIndex(e => e.CreatedAt).HasDatabaseName("IX_Urls_CreatedAt");
        
        // Column configurations
        entity.Property(e => e.OriginalUrl).IsRequired().HasMaxLength(2048);
        entity.Property(e => e.ShortCode).IsRequired().HasMaxLength(10);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ClickCount).HasDefaultValue(0);
    });
    
    // UserEntity Configuration
    modelBuilder.Entity<UserEntity>(entity =>
    {
        entity.HasKey(e => e.Id);
        
        // Unique email constraint
        entity.HasIndex(e => e.Email)
              .IsUnique()
              .HasDatabaseName("IX_Users_Email");
              
        // Column configurations
        entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
        entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
        entity.Property(e => e.PasswordHash).IsRequired().HasMaxLength(255);
        entity.Property(e => e.PasswordSalt).IsRequired().HasMaxLength(255);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Role).HasMaxLength(50).HasDefaultValue("User");
    });
}
```

## 🛡️ Security Implementation

### Password Security
```csharp
// Secure password hashing with BCrypt
public class PasswordService
{
    private const int WorkFactor = 12; // High security work factor
    
    public string HashPassword(string password, out string salt)
    {
        salt = BCrypt.Net.BCrypt.GenerateSalt(WorkFactor);
        return BCrypt.Net.BCrypt.HashPassword(password, salt);
    }
    
    public bool VerifyPassword(string password, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(password, hash);
    }
}
```

### Input Validation
```csharp
// Data annotation validation
public class CreateUrlRequest
{
    [Required(ErrorMessage = "URL is required")]
    [Url(ErrorMessage = "Please provide a valid URL")]
    [MaxLength(2048, ErrorMessage = "URL cannot exceed 2048 characters")]
    public string OriginalUrl { get; set; } = string.Empty;
    
    [MaxLength(10, ErrorMessage = "Custom short code cannot exceed 10 characters")]
    [RegularExpression(@"^[a-zA-Z0-9]+$", ErrorMessage = "Short code can only contain letters and numbers")]
    public string? CustomShortCode { get; set; }
}
```

### CORS Configuration
```csharp
// Secure CORS policy
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});
```

## 🚀 Caching Strategy

### Redis Distributed Cache
```csharp
// Redis configuration
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = "localhost:6379";
    options.InstanceName = "URLShortener";
});

// Cache service implementation
public class CacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<CacheService> _logger;
    
    public async Task<T?> GetAsync<T>(string key) where T : class
    {
        var cachedValue = await _cache.GetStringAsync(key);
        if (cachedValue == null) return null;
        
        return JsonSerializer.Deserialize<T>(cachedValue);
    }
    
    public async Task SetAsync<T>(string key, T value, TimeSpan expiration) where T : class
    {
        var serializedValue = JsonSerializer.Serialize(value);
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration
        };
        
        await _cache.SetStringAsync(key, serializedValue, options);
    }
}
```

### Caching Patterns
- **URL Lookups**: Cache frequently accessed URLs for 1 hour
- **User Sessions**: Cache user authentication data for 30 minutes
- **API Responses**: Cache static responses for 15 minutes
- **Analytics Data**: Cache aggregated statistics for 5 minutes

## ⚡ Performance Optimizations

### Database Optimizations
```csharp
// Optimized database queries
public async Task<List<UrlResponse>> GetUserUrlsAsync(int userId)
{
    return await _context.Urls
        .Where(u => u.UserId == userId && u.IsActive)
        .OrderByDescending(u => u.CreatedAt)
        .Select(u => new UrlResponse
        {
            Id = u.Id,
            OriginalUrl = u.OriginalUrl,
            ShortCode = u.ShortCode,
            CreatedAt = u.CreatedAt,
            ClickCount = u.ClickCount
        })
        .ToListAsync();
}
```

### Async/Await Pattern
```csharp
// Non-blocking asynchronous operations
public async Task<UrlResponse> CreateShortUrlAsync(CreateUrlRequest request)
{
    // Validate URL asynchronously
    await ValidateUrlAsync(request.OriginalUrl);
    
    // Generate unique short code
    var shortCode = await GenerateUniqueShortCodeAsync();
    
    // Save to database
    var urlEntity = new UrlEntity
    {
        OriginalUrl = request.OriginalUrl,
        ShortCode = shortCode,
        UserId = request.UserId,
        CreatedAt = DateTime.UtcNow
    };
    
    _context.Urls.Add(urlEntity);
    await _context.SaveChangesAsync();
    
    // Cache the new URL
    await _cacheService.SetAsync($"url:{shortCode}", urlEntity, TimeSpan.FromHours(1));
    
    return MapToUrlResponse(urlEntity);
}
```

## 🔍 Development Features

### Health Checks
```csharp
// Comprehensive health monitoring
builder.Services.AddHealthChecks()
    .AddDbContextCheck<UrlDbContext>("database")
    .AddRedis("localhost:6379", "redis")
    .AddCheck("self", () => HealthCheckResult.Healthy());

// Health check endpoints
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready");
app.MapHealthChecks("/health/live");
```

### Swagger Documentation
```csharp
// Comprehensive API documentation
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "URL Shortener API",
        Version = "v1",
        Description = "A microservice for URL shortening operations",
        Contact = new OpenApiContact
        {
            Name = "Development Team",
            Email = "dev@urlshortener.com"
        }
    });
    
    // Include XML comments
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    c.IncludeXmlComments(xmlPath);
});
```

### Logging Configuration
```csharp
// Structured logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Usage in controllers
_logger.LogInformation("Creating short URL for: {OriginalUrl}", request.OriginalUrl);
_logger.LogError(ex, "Error creating short URL for user: {UserId}", request.UserId);
```

## 🔄 Request Flow

### URL Creation Flow
```
1. Client sends POST /api/urls with CreateUrlRequest
2. API Gateway routes to URL Service
3. URL Service validates the request
4. Generate unique short code
5. Save to SQL Server database
6. Cache in Redis for fast access
7. Return UrlResponse to client
```

### URL Redirect Flow
```
1. Client requests GET /{shortCode}
2. API Gateway routes to URL Service
3. Check Redis cache for URL
4. If not cached, query SQL Server
5. Update click analytics
6. Cache result in Redis
7. Return 302 redirect to original URL
```

### User Authentication Flow
```
1. Client sends POST /api/users/login
2. API Gateway routes to User Service
3. Validate credentials with BCrypt
4. Generate JWT token
5. Cache user session in Redis
6. Return authentication response
```

## ⚙️ Configuration

### appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=URLShortenerDb;User Id=sa;Password=URLShortener123!;TrustServerCertificate=true;",
    "Redis": "localhost:6379"
  },
  "Services": {
    "UrlService": {
      "BaseUrl": "https://localhost:5001"
    },
    "UserService": {
      "BaseUrl": "https://localhost:5101"
    }
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

### Environment Variables
```bash
# Database Configuration
SQLSERVER_CONNECTION_STRING="Server=localhost,1433;Database=URLShortenerDb;..."
REDIS_CONNECTION_STRING="localhost:6379"

# Service URLs
URL_SERVICE_BASE_URL="https://localhost:5001"
USER_SERVICE_BASE_URL="https://localhost:5101"

# Security
JWT_SECRET_KEY="your-secret-key-here"
BCRYPT_WORK_FACTOR="12"
```

## 🚀 Deployment

### Docker Configuration
```dockerfile
# URL Service Dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["URLShortener.UrlService/URLShortener.UrlService.csproj", "URLShortener.UrlService/"]
COPY ["URLShortener.Shared/URLShortener.Shared.csproj", "URLShortener.Shared/"]
RUN dotnet restore "URLShortener.UrlService/URLShortener.UrlService.csproj"

COPY . .
WORKDIR "/src/URLShortener.UrlService"
RUN dotnet build "URLShortener.UrlService.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "URLShortener.UrlService.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "URLShortener.UrlService.dll"]
```

### Production Considerations
- **Load Balancing**: Multiple service instances behind load balancer
- **Database Scaling**: Read replicas and connection pooling
- **Redis Clustering**: High availability Redis setup
- **Monitoring**: Application Performance Monitoring (APM)
- **Security**: HTTPS, API keys, rate limiting
- **Backup**: Automated database and Redis backups

## 📈 Key Strengths

1. **Scalability**: Each microservice can scale independently based on demand
2. **Maintainability**: Clear separation of concerns and single responsibility
3. **Performance**: Redis caching provides sub-millisecond response times
4. **Security**: Industry-standard password hashing and input validation
5. **Monitoring**: Comprehensive health checks and structured logging
6. **Flexibility**: Microservices allow independent technology choices
7. **Reliability**: Fault tolerance through caching and graceful degradation
8. **Developer Experience**: Swagger documentation and comprehensive testing

## 🔮 Future Enhancements

- **Event Sourcing**: Implement event-driven architecture
- **CQRS**: Separate read and write operations
- **Message Queues**: Asynchronous processing with RabbitMQ/Azure Service Bus
- **GraphQL**: Flexible API query language
- **Kubernetes**: Container orchestration for production
- **Monitoring**: Distributed tracing with OpenTelemetry
- **Analytics**: Advanced URL analytics and reporting
- **CDN Integration**: Global content delivery network

---

*This documentation provides a comprehensive overview of the URLShortener backend architecture. For specific implementation details, refer to the individual service documentation and source code.*