# 🏗️ URLShortener System Flow Documentation

## 📋 **System Overview**

The URLShortener is a **microservices-based application** with a React frontend, API Gateway, and multiple backend services, all integrated with Redis caching for optimal performance.

## 🏛️ **Architecture Overview**

```
┌─────────────────┐    ┌──────────────────┐    ┌─────────────────┐
│   React Client  │────│   API Gateway    │────│  Microservices  │
│   (Port 3000)   │    │   (Port 5280)    │    │                 │
└─────────────────┘    └──────────────────┘    └─────────────────┘
                                │                        │
                                │                        │
                       ┌────────▼────────┐      ┌────────▼────────┐
                       │     Redis       │      │   SQL Server    │
                       │   (Port 6379)   │      │   (Port 1433)   │
                       └─────────────────┘      └─────────────────┘
```

---

## 🔄 **Complete System Flow**

### **1. 🌐 Frontend Layer (React Client)**

#### **📍 Entry Point: React Application**
- **Port**: 3000 (development) / 443 (production)
- **Technology**: React 18 + Vite
- **Location**: `URLShortener.WebApp.Client`

#### **🎯 User Interface Components**
```
HomePage.jsx
├── AuthModal.jsx (Login/Register)
├── URL Creation Form
├── Enhanced Features (Title, Expiration)
└── Success Display

DashboardPage.jsx (Protected)
├── User Statistics
├── URL Management (CRUD)
├── Analytics Display
└── Bulk Operations

ProtectedRoute.jsx
├── Authentication Check
├── Loading States
└── Access Control
```

#### **🔗 Frontend Flow**
1. **User visits** → React app loads
2. **Authentication check** → AuthContext validates session
3. **Route protection** → ProtectedRoute guards dashboard
4. **API calls** → All requests go through API Gateway
5. **State management** → React Context + localStorage

---

### **2. 🌉 API Gateway Layer**

#### **📍 Entry Point: Ocelot Gateway**
- **Port**: 5280 (HTTPS) / 5281 (HTTP)
- **Technology**: ASP.NET Core + Ocelot
- **Location**: `URLShortener.ApiGateway`

#### **🛣️ Request Routing Flow**
```
Client Request
    │
    ▼
┌─────────────────────────────────────────┐
│           API Gateway                   │
│  ┌─────────────────────────────────────┐│
│  │        Middleware Pipeline          ││
│  │  1. CORS Middleware                 ││
│  │  2. Response Caching                ││
│  │  3. Custom Caching Middleware       ││
│  │  4. Authentication (if needed)      ││
│  │  5. Rate Limiting (future)          ││
│  └─────────────────────────────────────┘│
│                    │                    │
│                    ▼                    │
│  ┌─────────────────────────────────────┐│
│  │         Ocelot Routing              ││
│  │  /api/users/* → UserService         ││
│  │  /api/urls/*  → UrlService          ││
│  │  /{shortCode} → UrlService          ││
│  │  /health      → Gateway Health      ││
│  └─────────────────────────────────────┘│
└─────────────────────────────────────────┘
    │
    ▼
Target Microservice
```

#### **🔄 Gateway Processing**
1. **Request arrives** at API Gateway
2. **CORS headers** added for cross-origin requests
3. **Caching middleware** checks for cached responses
4. **Ocelot routing** determines target service
5. **Request forwarded** to appropriate microservice
6. **Response cached** (if applicable)
7. **Response returned** to client

---

### **3. 👤 User Service Flow**

#### **📍 Service Details**
- **Port**: 5100 (HTTPS) / 5101 (HTTP)
- **Technology**: ASP.NET Core + Entity Framework
- **Database**: SQL Server (UserDbContext)
- **Location**: `URLShortener.UserService`

#### **🔄 User Registration Flow**
```
POST /api/users/register
    │
    ▼
┌─────────────────────────────────────────┐
│         UsersController                 │
│  ┌─────────────────────────────────────┐│
│  │  1. Validate Request Data           ││
│  │     - Email format                  ││
│  │     - Password strength             ││
│  │     - Required fields               ││
│  └─────────────────────────────────────┘│
│                    │                    │
│                    ▼                    │
│  ┌─────────────────────────────────────┐│
│  │  2. UserService.RegisterAsync()     ││
│  │     - Check email availability      ││
│  │     - Hash password                 ││
│  │     - Create user entity            ││
│  │     - Save to database              ││
│  └─────────────────────────────────────┘│
│                    │                    │
│                    ▼                    │
│  ┌─────────────────────────────────────┐│
│  │  3. Cache User Data                 ││
│  │     - Cache user profile            ││
│  │     - Cache email lookup            ││
│  │     - Set cache TTL                 ││
│  └─────────────────────────────────────┘│
└─────────────────────────────────────────┘
    │
    ▼
Return UserResponse
```

#### **🔐 User Authentication Flow**
```
POST /api/users/login
    │
    ▼
┌─────────────────────────────────────────┐
│         Authentication Process          │
│  ┌─────────────────────────────────────┐│
│  │  1. Validate Credentials            ││
│  │     - Find user by email            ││
│  │     - Verify password hash          ││
│  │     - Check user is active          ││
│  └─────────────────────────────────────┘│
│                    │                    │
│                    ▼                    │
│  ┌─────────────────────────────────────┐│
│  │  2. Create Session                  ││
│  │     - Generate session data         ││
│  │     - Cache session info            ││
│  │     - Update last login             ││
│  └─────────────────────────────────────┘│
│                    │                    │
│                    ▼                    │
│  ┌─────────────────────────────────────┐│
│  │  3. Cache User Profile              ││
│  │     - Cache for quick access        ││
│  │     - Set appropriate TTL           ││
│  └─────────────────────────────────────┘│
└─────────────────────────────────────────┘
    │
    ▼
Return UserResponse + Session
```

#### **📊 User Service Cache Strategy**
```
Cache Keys:
├── user:profile:{userId}     → UserResponse (45 min TTL)
├── user:email:{email}        → UserResponse (30 min TTL)
├── user:session:{userId}     → Session data (120 min TTL)
├── user:search:{query}       → Search results (15 min TTL)
└── user:email:available:{email} → Boolean (5 min TTL)
```

---

### **4. 🔗 URL Service Flow**

#### **📍 Service Details**
- **Port**: 5000 (HTTPS) / 5001 (HTTP)
- **Technology**: ASP.NET Core + Entity Framework
- **Database**: SQL Server (UrlDbContext)
- **Location**: `URLShortener.UrlService`

#### **🔄 URL Creation Flow**
```
POST /api/urls
    │
    ▼
┌─────────────────────────────────────────┐
│         UrlsController                  │
│  ┌─────────────────────────────────────┐│
│  │  1. Validate Request                ││
│  │     - URL format validation         ││
│  │     - Custom code availability      ││
│  │     - User authorization            ││
│  └─────────────────────────────────────┘│
│                    │                    │
│                    ▼                    │
│  ┌─────────────────────────────────────┐│
│  │  2. UrlService.CreateShortUrlAsync()││
│  │     - Generate/validate short code  ││
│  │     - Create URL entity             ││
│  │     - Save to database              ││
│  │     - Initialize click count        ││
│  └─────────────────────────────────────┘│
│                    │                    │
│                    ▼                    │
│  ┌─────────────────────────────────────┐│
│  │  3. Cache URL Data                  ││
│  │     - Cache redirect mapping        ││
│  │     - Cache URL info                ││
│  │     - Mark code as unavailable      ││
│  │     - Invalidate user URLs cache    ││
│  └─────────────────────────────────────┘│
└─────────────────────────────────────────┘
    │
    ▼
Return UrlResponse
```

#### **⚡ URL Redirection Flow (Most Critical)**
```
GET /{shortCode}
    │
    ▼
┌─────────────────────────────────────────┐
│         High-Performance Redirection    │
│  ┌─────────────────────────────────────┐│
│  │  1. Check Redis Cache               ││
│  │     Key: url:redirect:{shortCode}   ││
│  │     ┌─────────────┐ ┌─────────────┐ ││
│  │     │ Cache Hit   │ │ Cache Miss  │ ││
│  │     │ (Sub-ms)    │ │ (DB Query)  │ ││
│  │     └─────────────┘ └─────────────┘ ││
│  └─────────────────────────────────────┘│
│                    │                    │
│                    ▼                    │
│  ┌─────────────────────────────────────┐│
│  │  2. Background Click Tracking       ││
│  │     - Fire-and-forget increment     ││
│  │     - Update last accessed time     ││
│  │     - Cache click count             ││
│  └─────────────────────────────────────┘│
│                    │                    │
│                    ▼                    │
│  ┌─────────────────────────────────────┐│
│  │  3. Return Redirect Response        ││
│  │     - HTTP 302 Redirect             ││
│  │     - Location header               ││
│  │     - Cache headers                 ││
│  └─────────────────────────────────────┘│
└─────────────────────────────────────────┘
    │
    ▼
Browser redirects to original URL
```

#### **📊 URL Service Cache Strategy**
```
Cache Keys:
├── url:redirect:{shortCode}  → Original URL (1-24 hrs TTL)
├── url:info:{shortCode}      → UrlResponse (60 min TTL)
├── url:user:{userId}         → List<UrlResponse> (15 min TTL)
├── url:available:{shortCode} → Boolean (5 min TTL)
├── url:clicks:{shortCode}    → Click count (15 min TTL)
└── url:stats:{shortCode}     → Analytics data (30 min TTL)

Smart TTL Strategy:
├── Popular URLs (>100 clicks) → 24 hours
├── Regular URLs              → 1 hour
└── New URLs                  → 30 minutes
```

---

### **5. 🔄 Redis Caching Layer**

#### **📍 Cache Infrastructure**
- **Port**: 6379
- **Technology**: Redis 7
- **Purpose**: Performance optimization + Session storage

#### **🚀 Cache Performance Flow**
```
Application Request
    │
    ▼
┌─────────────────────────────────────────┐
│           Cache Strategy                │
│                                         │
│  ┌─────────────────────────────────────┐│
│  │        Cache-Aside Pattern          ││
│  │                                     ││
│  │  1. Check Cache                     ││
│  │     ├─ Hit: Return cached data      ││
│  │     └─ Miss: Query database         ││
│  │                                     ││
│  │  2. Update Cache                    ││
│  │     ├─ Store result in Redis        ││
│  │     └─ Set appropriate TTL          ││
│  │                                     ││
│  │  3. Cache Invalidation              ││
│  │     ├─ On data updates              ││
│  │     ├─ Pattern-based deletion       ││
│  │     └─ TTL expiration               ││
│  └─────────────────────────────────────┘│
└─────────────────────────────────────────┘
```

#### **🎯 Cache Invalidation Strategy**
```
Data Update Event
    │
    ▼
┌─────────────────────────────────────────┐
│        Invalidation Cascade             │
│                                         │
│  URL Update:                            │
│  ├── url:redirect:{shortCode}           │
│  ├── url:info:{shortCode}               │
│  ├── url:user:{userId}                  │
│  └── url:stats:{shortCode}              │
│                                         │
│  User Update:                           │
│  ├── user:profile:{userId}              │
│  ├── user:email:{email}                 │
│  ├── user:session:{userId}              │
│  └── user:search:*                      │
│                                         │
│  Pattern Deletion:                      │
│  ├── user:*:{userId}                    │
│  ├── url:*:{shortCode}                  │
│  └── gateway:/api/users/{userId}*       │
└─────────────────────────────────────────┘
```

---

### **6. 💾 Database Layer**

#### **📍 Database Architecture**
```
SQL Server Instance
├── URLShortenerUserDb
│   ├── Users Table
│   │   ├── Id (Primary Key)
│   │   ├── Name, Email (Unique)
│   │   ├── PasswordHash
│   │   ├── IsActive, CreatedAt
│   │   └── LastLoginAt
│   └── Indexes
│       ├── IX_Users_Email (Unique)
│       └── IX_Users_IsActive
│
└── URLShortenerUrlService
    ├── Urls Table
    │   ├── Id (Primary Key)
    │   ├── OriginalUrl, ShortCode (Unique)
    │   ├── Title, UserId (Foreign Key)
    │   ├── ClickCount, IsActive
    │   ├── CreatedAt, ExpiresAt
    │   └── LastAccessedAt
    └── Indexes
        ├── IX_Urls_ShortCode (Unique)
        ├── IX_Urls_UserId
        ├── IX_Urls_IsActive
        └── IX_Urls_CreatedAt
```

#### **🔄 Database Transaction Flow**
```
Service Request
    │
    ▼
┌─────────────────────────────────────────┐
│         Entity Framework Core           │
│                                         │
│  ┌─────────────────────────────────────┐│
│  │  1. DbContext Resolution            ││
│  │     - Dependency injection          ││
│  │     - Connection string             ││
│  │     - Connection pooling            ││
│  └─────────────────────────────────────┘│
│                    │                    │
│                    ▼                    │
│  ┌─────────────────────────────────────┐│
│  │  2. Query Execution                 ││
│  │     - LINQ to SQL translation       ││
│  │     - Parameter binding             ││
│  │     - Query optimization            ││
│  └─────────────────────────────────────┘│
│                    │                    │
│                    ▼                    │
│  ┌─────────────────────────────────────┐│
│  │  3. Change Tracking                 ││
│  │     - Entity state management       ││
│  │     - Automatic timestamps          ││
│  │     - Validation rules              ││
│  └─────────────────────────────────────┘│
└─────────────────────────────────────────┘
    │
    ▼
SQL Server Database
```

---

## 🔄 **Complete User Journey Flows**

### **🎯 Scenario 1: Anonymous User Creates URL**

```
1. User visits homepage
   └── React app loads → AuthContext checks session → No auth required

2. User enters URL in form
   └── Form validation → URL format check → Real-time feedback

3. User submits form
   └── POST /api/urls → API Gateway → UrlService

4. UrlService processes request
   ├── Validate URL format
   ├── Generate unique short code
   ├── Save to database
   └── Cache redirect mapping

5. Success response returned
   ├── Display short URL
   ├── Show copy/visit buttons
   └── Display basic analytics

6. User clicks short URL
   ├── GET /{shortCode} → API Gateway → UrlService
   ├── Redis cache hit (sub-millisecond)
   ├── Background click counting
   └── HTTP 302 redirect to original URL
```

### **🎯 Scenario 2: Registered User Full Workflow**

```
1. User Registration
   ├── POST /api/users/register → UserService
   ├── Email availability check (cached)
   ├── Password hashing
   ├── Database save
   ├── Cache user profile
   └── Return user data + session

2. User Login (subsequent visits)
   ├── POST /api/users/login → UserService
   ├── Credential validation
   ├── Session creation
   ├── Cache update
   └── Frontend state update

3. URL Creation with Advanced Features
   ├── POST /api/urls (with userId, title, expiration)
   ├── User-specific validation
   ├── Enhanced URL entity
   ├── Cache invalidation (user URLs list)
   └── Dashboard link provided

4. Dashboard Access
   ├── GET /dashboard → Protected route check
   ├── GET /api/urls/user/{userId} → Cached user URLs
   ├── Display statistics and management UI
   └── Real-time analytics

5. URL Management
   ├── Edit: PUT /api/urls/{id} → Cache invalidation
   ├── Delete: DELETE /api/urls/{id} → Cache cleanup
   └── Analytics: Real-time click tracking

6. High-Performance URL Access
   ├── Popular URLs cached for 24 hours
   ├── Sub-millisecond redirect responses
   ├── Background analytics processing
   └── Automatic cache warming
```

### **🎯 Scenario 3: High-Traffic Performance**

```
1. Load Balancing (Future)
   ├── Multiple service instances
   ├── API Gateway distribution
   └── Database connection pooling

2. Cache Optimization
   ├── Popular URLs → 24-hour cache
   ├── Regular URLs → 1-hour cache
   ├── Cache warming strategies
   └── Intelligent TTL management

3. Background Processing
   ├── Asynchronous click counting
   ├── Analytics data aggregation
   ├── Cache preloading
   └── Database optimization

4. Performance Monitoring
   ├── Response time tracking
   ├── Cache hit/miss ratios
   ├── Database query optimization
   └── Resource utilization monitoring
```

---

## 📊 **Performance Characteristics**

### **⚡ Response Time Targets**
- **URL Redirection**: < 10ms (cached), < 50ms (uncached)
- **URL Creation**: < 100ms
- **User Authentication**: < 200ms
- **Dashboard Loading**: < 500ms
- **API Gateway Routing**: < 5ms

### **🚀 Throughput Targets**
- **URL Redirections**: > 1000 RPS
- **URL Creation**: > 100 RPS
- **User Operations**: > 50 RPS
- **Concurrent Users**: > 500

### **💾 Cache Performance**
- **Cache Hit Ratio**: > 90% for URL redirections
- **Cache Response Time**: < 1ms
- **Cache Memory Usage**: < 1GB for 1M URLs
- **Cache Invalidation**: < 10ms

---

## 🔧 **System Configuration**

### **🌐 Port Configuration**
```
Frontend (React):     3000 (dev) / 443 (prod)
API Gateway:          5280 (HTTPS) / 5281 (HTTP)
UrlService:           5000 (HTTPS) / 5001 (HTTP)
UserService:          5100 (HTTPS) / 5101 (HTTP)
WebApp Server:        5200 (HTTPS) / 5201 (HTTP)
Redis:                6379
SQL Server:           1433
```

### **🔄 Service Dependencies**
```
React Client
    ↓
API Gateway (Ocelot)
    ↓
┌─────────────┬─────────────┐
│ UserService │ UrlService  │
└─────────────┴─────────────┘
    ↓               ↓
┌─────────────┬─────────────┐
│ UserDbContext│ UrlDbContext│
└─────────────┴─────────────┘
    ↓               ↓
    SQL Server Database
            ↓
        Redis Cache
```

### **📡 Communication Patterns**
- **Frontend ↔ Gateway**: HTTP/HTTPS REST APIs
- **Gateway ↔ Services**: HTTP service-to-service calls
- **Services ↔ Database**: Entity Framework Core
- **Services ↔ Redis**: StackExchange.Redis client
- **Background Tasks**: Fire-and-forget async operations

---

## 🎯 **Key System Benefits**

### **🚀 Performance**
- **Sub-millisecond redirections** for cached URLs
- **Horizontal scalability** through microservices
- **Intelligent caching** with dynamic TTL
- **Background processing** for non-critical operations

### **🛡️ Reliability**
- **Graceful degradation** when Redis is unavailable
- **Database connection pooling** for stability
- **Comprehensive error handling** across all layers
- **Health checks** for monitoring

### **🔧 Maintainability**
- **Microservices architecture** for independent deployment
- **Clean separation of concerns**
- **Comprehensive logging** and monitoring
- **Extensive integration testing**

### **📈 Scalability**
- **Stateless services** for easy horizontal scaling
- **Redis clustering** support for cache scaling
- **Database sharding** capabilities (future)
- **CDN integration** for global performance (future)

This system flow provides **enterprise-level URL shortening** with optimal performance, reliability, and scalability characteristics.