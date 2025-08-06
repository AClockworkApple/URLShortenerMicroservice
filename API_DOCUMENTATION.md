# 🚀 URLShortener API Documentation

## 📋 Table of Contents
- [Overview](#overview)
- [API Gateway Configuration](#api-gateway-configuration)
- [Authentication](#authentication)
- [Base URLs](#base-urls)
- [URL Service API](#url-service-api)
- [User Service API](#user-service-api)
- [Response Format](#response-format)
- [Error Handling](#error-handling)
- [Rate Limiting](#rate-limiting)
- [Examples](#examples)
- [Testing](#testing)

## 🎯 Overview

The URLShortener API provides a comprehensive RESTful interface for URL shortening, user management, and analytics. The API follows REST principles and returns JSON responses with standardized error handling.

### Key Features
- **RESTful Design**: Standard HTTP methods and status codes
- **JSON Responses**: Consistent data format across all endpoints
- **Error Handling**: Standardized error responses with detailed messages
- **Rate Limiting**: Protection against abuse and excessive usage
- **Swagger Documentation**: Interactive API documentation
- **CORS Support**: Cross-origin resource sharing enabled

## 🌐 API Gateway Configuration

The API Gateway (Ocelot) routes requests to appropriate microservices:

### Gateway Routes
```json
{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/users/{everything}",
      "DownstreamScheme": "https",
      "DownstreamHostAndPorts": [{"Host": "localhost", "Port": 5270}],
      "UpstreamPathTemplate": "/api/users/{everything}",
      "UpstreamHttpMethod": ["GET", "POST", "PUT", "DELETE"],
      "Key": "users"
    },
    {
      "DownstreamPathTemplate": "/api/urls/{everything}",
      "DownstreamScheme": "https", 
      "DownstreamHostAndPorts": [{"Host": "localhost", "Port": 5001}],
      "UpstreamPathTemplate": "/api/urls/{everything}",
      "UpstreamHttpMethod": ["GET", "POST", "PUT", "DELETE"],
      "Key": "urls"
    },
    {
      "DownstreamPathTemplate": "/api/urls/{shortCode}",
      "DownstreamScheme": "https",
      "DownstreamHostAndPorts": [{"Host": "localhost", "Port": 5001}],
      "UpstreamPathTemplate": "/{shortCode}",
      "UpstreamHttpMethod": ["GET"],
      "Key": "redirect"
    }
  ],
  "GlobalConfiguration": {
    "BaseUrl": "https://localhost:5280",
    "RateLimitOptions": {
      "QuotaExceededMessage": "Rate limit exceeded",
      "HttpStatusCode": 429
    }
  }
}
```

## 🔐 Authentication

### Authentication Methods
- **JWT Bearer Tokens**: For authenticated requests
- **Anonymous Access**: For public URL shortening

### Headers
```http
Authorization: Bearer <jwt_token>
Content-Type: application/json
Accept: application/json
```

## 🌍 Base URLs

### Development Environment
- **API Gateway**: `https://localhost:5280`
- **URL Service**: `https://localhost:5001`
- **User Service**: `https://localhost:5101`
- **WebApp Server**: `https://localhost:5201`

### Service Health Checks
- **URL Service Health**: `https://localhost:5001/health`
- **User Service Health**: `https://localhost:5101/health`
- **API Gateway Health**: `https://localhost:5280/health`

## 🔗 URL Service API

### Base Path: `/api/urls`

#### Create Short URL
Creates a new shortened URL from a long URL.

```http
POST /api/urls
```

**Request Body:**
```json
{
  "originalUrl": "https://www.example.com/very/long/url/path",
  "customShortCode": "mycode", // Optional
  "title": "My Example URL", // Optional
  "expiresAt": "2024-12-31T23:59:59Z", // Optional
  "userId": 123 // Optional, for authenticated users
}
```

**Response (201 Created):**
```json
{
  "success": true,
  "message": "URL created successfully",
  "data": {
    "id": 1,
    "originalUrl": "https://www.example.com/very/long/url/path",
    "shortCode": "abc123",
    "shortUrl": "https://localhost:5280/abc123",
    "title": "My Example URL",
    "userId": 123,
    "createdAt": "2024-01-15T10:30:00Z",
    "expiresAt": "2024-12-31T23:59:59Z",
    "clickCount": 0,
    "isActive": true
  },
  "timestamp": "2024-01-15T10:30:00Z"
}
```

**Validation Rules:**
- `originalUrl`: Required, valid URL format, max 2048 characters
- `customShortCode`: Optional, alphanumeric only, max 10 characters, must be unique
- `title`: Optional, max 200 characters
- `expiresAt`: Optional, must be future date

---

#### Get URL Information
Retrieves information about a shortened URL without redirecting.

```http
GET /api/urls/{shortCode}
```

**Path Parameters:**
- `shortCode` (string): The short code identifier

**Response (200 OK):**
```json
{
  "success": true,
  "message": "URL retrieved successfully",
  "data": {
    "id": 1,
    "originalUrl": "https://www.example.com/very/long/url/path",
    "shortCode": "abc123",
    "shortUrl": "https://localhost:5280/abc123",
    "title": "My Example URL",
    "userId": 123,
    "createdAt": "2024-01-15T10:30:00Z",
    "lastAccessedAt": "2024-01-15T15:45:00Z",
    "expiresAt": "2024-12-31T23:59:59Z",
    "clickCount": 42,
    "isActive": true
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

---

#### Redirect to Original URL
Redirects to the original URL and increments click count.

```http
GET /{shortCode}
```

**Path Parameters:**
- `shortCode` (string): The short code identifier

**Response (302 Found):**
```http
HTTP/1.1 302 Found
Location: https://www.example.com/very/long/url/path
```

**Response (404 Not Found) - If URL doesn't exist or expired:**
```json
{
  "success": false,
  "message": "URL not found or has expired",
  "error": {
    "code": "URL_NOT_FOUND",
    "details": "The requested short URL does not exist or has expired"
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

---

#### Get User URLs
Retrieves all URLs created by a specific user.

```http
GET /api/urls/user/{userId}
```

**Path Parameters:**
- `userId` (integer): The user's ID

**Query Parameters:**
- `page` (integer): Page number (default: 1)
- `limit` (integer): Items per page (default: 10, max: 100)
- `sortBy` (string): Sort field (createdAt, clickCount, title)
- `sortOrder` (string): Sort direction (asc, desc)

**Response (200 OK):**
```json
{
  "success": true,
  "message": "User URLs retrieved successfully",
  "data": [
    {
      "id": 1,
      "originalUrl": "https://www.example.com/page1",
      "shortCode": "abc123",
      "shortUrl": "https://localhost:5280/abc123",
      "title": "Example Page 1",
      "createdAt": "2024-01-15T10:30:00Z",
      "clickCount": 42,
      "isActive": true
    },
    {
      "id": 2,
      "originalUrl": "https://www.example.com/page2",
      "shortCode": "def456",
      "shortUrl": "https://localhost:5280/def456",
      "title": "Example Page 2",
      "createdAt": "2024-01-14T09:15:00Z",
      "clickCount": 18,
      "isActive": true
    }
  ],
  "pagination": {
    "currentPage": 1,
    "totalPages": 3,
    "totalItems": 25,
    "itemsPerPage": 10
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

---

#### Check Short Code Availability
Checks if a custom short code is available for use.

```http
GET /api/urls/check/{shortCode}
```

**Path Parameters:**
- `shortCode` (string): The short code to check

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Short code availability checked",
  "data": {
    "shortCode": "mycode",
    "isAvailable": true
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

---

#### Update URL
Updates properties of an existing URL (title, expiration, etc.).

```http
PUT /api/urls/{id}
```

**Path Parameters:**
- `id` (integer): The URL's ID

**Request Body:**
```json
{
  "title": "Updated Title",
  "expiresAt": "2024-12-31T23:59:59Z",
  "isActive": true
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "URL updated successfully",
  "data": {
    "id": 1,
    "originalUrl": "https://www.example.com/very/long/url/path",
    "shortCode": "abc123",
    "title": "Updated Title",
    "expiresAt": "2024-12-31T23:59:59Z",
    "isActive": true,
    "updatedAt": "2024-01-15T16:00:00Z"
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

---

#### Delete URL
Soft deletes a URL (marks as inactive).

```http
DELETE /api/urls/{id}
```

**Path Parameters:**
- `id` (integer): The URL's ID

**Query Parameters:**
- `userId` (integer): Optional, for authorization check

**Response (200 OK):**
```json
{
  "success": true,
  "message": "URL deleted successfully",
  "data": true,
  "timestamp": "2024-01-15T16:00:00Z"
}
```

---

#### Get URL Analytics
Retrieves detailed analytics for a URL.

```http
GET /api/urls/analytics/{shortCode}
```

**Path Parameters:**
- `shortCode` (string): The short code identifier

**Query Parameters:**
- `period` (string): Time period (day, week, month, year, all)
- `startDate` (string): Start date (ISO 8601 format)
- `endDate` (string): End date (ISO 8601 format)

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Analytics retrieved successfully",
  "data": {
    "shortCode": "abc123",
    "totalClicks": 156,
    "uniqueClicks": 89,
    "clicksByDate": [
      {"date": "2024-01-15", "clicks": 23},
      {"date": "2024-01-14", "clicks": 18}
    ],
    "topReferrers": [
      {"referrer": "google.com", "clicks": 45},
      {"referrer": "facebook.com", "clicks": 23}
    ],
    "topCountries": [
      {"country": "US", "clicks": 78},
      {"country": "UK", "clicks": 34}
    ]
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

## 👤 User Service API

### Base Path: `/api/users`

#### Register User
Creates a new user account.

```http
POST /api/users/register
```

**Request Body:**
```json
{
  "email": "user@example.com",
  "name": "John Doe",
  "password": "SecurePassword123!"
}
```

**Response (201 Created):**
```json
{
  "success": true,
  "message": "User registered successfully",
  "data": {
    "id": 123,
    "email": "user@example.com",
    "name": "John Doe",
    "role": "User",
    "createdAt": "2024-01-15T10:30:00Z",
    "isActive": true
  },
  "timestamp": "2024-01-15T10:30:00Z"
}
```

**Validation Rules:**
- `email`: Required, valid email format, unique, max 255 characters
- `name`: Required, max 100 characters
- `password`: Required, min 8 characters, must contain uppercase, lowercase, number, and special character

---

#### Login User
Authenticates a user and returns a JWT token.

```http
POST /api/users/login
```

**Request Body:**
```json
{
  "email": "user@example.com",
  "password": "SecurePassword123!"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Login successful",
  "data": {
    "user": {
      "id": 123,
      "email": "user@example.com",
      "name": "John Doe",
      "role": "User"
    },
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "expiresAt": "2024-01-16T10:30:00Z"
  },
  "timestamp": "2024-01-15T10:30:00Z"
}
```

---

#### Get User Profile
Retrieves the current user's profile information.

```http
GET /api/users/profile
```

**Headers:**
```http
Authorization: Bearer <jwt_token>
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Profile retrieved successfully",
  "data": {
    "id": 123,
    "email": "user@example.com",
    "name": "John Doe",
    "role": "User",
    "createdAt": "2024-01-15T10:30:00Z",
    "lastLoginAt": "2024-01-15T16:00:00Z",
    "urlCount": 15,
    "totalClicks": 342
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

---

#### Get User by ID
Retrieves a specific user's information.

```http
GET /api/users/{id}
```

**Path Parameters:**
- `id` (integer): The user's ID

**Response (200 OK):**
```json
{
  "success": true,
  "message": "User retrieved successfully",
  "data": {
    "id": 123,
    "email": "user@example.com",
    "name": "John Doe",
    "role": "User",
    "createdAt": "2024-01-15T10:30:00Z",
    "isActive": true
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

---

#### Update User Profile
Updates user profile information.

```http
PUT /api/users/{id}
```

**Path Parameters:**
- `id` (integer): The user's ID

**Request Body:**
```json
{
  "name": "John Smith",
  "email": "johnsmith@example.com"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "User updated successfully",
  "data": {
    "id": 123,
    "email": "johnsmith@example.com",
    "name": "John Smith",
    "role": "User",
    "updatedAt": "2024-01-15T16:00:00Z"
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

---

#### Change Password
Changes the user's password.

```http
POST /api/users/change-password
```

**Request Body:**
```json
{
  "currentPassword": "OldPassword123!",
  "newPassword": "NewSecurePassword456!",
  "confirmPassword": "NewSecurePassword456!"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Password changed successfully",
  "data": true,
  "timestamp": "2024-01-15T16:00:00Z"
}
```

---

#### Logout User
Invalidates the user's current session.

```http
POST /api/users/logout
```

**Headers:**
```http
Authorization: Bearer <jwt_token>
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Logout successful",
  "data": true,
  "timestamp": "2024-01-15T16:00:00Z"
}
```

---

#### Delete User Account
Soft deletes a user account.

```http
DELETE /api/users/{id}
```

**Path Parameters:**
- `id` (integer): The user's ID

**Response (200 OK):**
```json
{
  "success": true,
  "message": "User account deleted successfully",
  "data": true,
  "timestamp": "2024-01-15T16:00:00Z"
}
```

## 📋 Response Format

### Standard Response Structure
All API responses follow a consistent format:

```json
{
  "success": boolean,
  "message": "string",
  "data": any,
  "error": {
    "code": "string",
    "details": "string",
    "validationErrors": ["string"]
  },
  "pagination": {
    "currentPage": number,
    "totalPages": number,
    "totalItems": number,
    "itemsPerPage": number
  },
  "timestamp": "ISO 8601 datetime"
}
```

### Success Response
```json
{
  "success": true,
  "message": "Operation completed successfully",
  "data": { /* response data */ },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

### Error Response
```json
{
  "success": false,
  "message": "Operation failed",
  "error": {
    "code": "VALIDATION_ERROR",
    "details": "One or more validation errors occurred",
    "validationErrors": [
      "Email is required",
      "Password must be at least 8 characters"
    ]
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

## ❌ Error Handling

### HTTP Status Codes
- **200 OK**: Successful GET, PUT, DELETE operations
- **201 Created**: Successful POST operations
- **400 Bad Request**: Invalid request data or validation errors
- **401 Unauthorized**: Authentication required or invalid token
- **403 Forbidden**: Insufficient permissions
- **404 Not Found**: Resource not found
- **409 Conflict**: Resource already exists (e.g., duplicate email)
- **429 Too Many Requests**: Rate limit exceeded
- **500 Internal Server Error**: Server-side error

### Error Codes
- `VALIDATION_ERROR`: Input validation failed
- `AUTHENTICATION_REQUIRED`: User must be authenticated
- `AUTHORIZATION_FAILED`: Insufficient permissions
- `RESOURCE_NOT_FOUND`: Requested resource doesn't exist
- `DUPLICATE_RESOURCE`: Resource already exists
- `RATE_LIMIT_EXCEEDED`: Too many requests
- `URL_EXPIRED`: Short URL has expired
- `URL_INACTIVE`: Short URL has been deactivated
- `INVALID_SHORT_CODE`: Short code format is invalid
- `SHORT_CODE_UNAVAILABLE`: Custom short code already taken

### Example Error Responses

**Validation Error (400):**
```json
{
  "success": false,
  "message": "Validation failed",
  "error": {
    "code": "VALIDATION_ERROR",
    "details": "The request contains invalid data",
    "validationErrors": [
      "Original URL is required",
      "Custom short code can only contain letters and numbers"
    ]
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

**Authentication Error (401):**
```json
{
  "success": false,
  "message": "Authentication required",
  "error": {
    "code": "AUTHENTICATION_REQUIRED",
    "details": "A valid JWT token is required to access this resource"
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

**Rate Limit Error (429):**
```json
{
  "success": false,
  "message": "Rate limit exceeded",
  "error": {
    "code": "RATE_LIMIT_EXCEEDED",
    "details": "Too many requests. Please try again later.",
    "retryAfter": 60
  },
  "timestamp": "2024-01-15T16:00:00Z"
}
```

## 🚦 Rate Limiting

### Rate Limit Configuration
- **Anonymous Users**: 100 requests per hour
- **Authenticated Users**: 1000 requests per hour
- **URL Creation**: 50 new URLs per hour per user
- **Burst Limit**: 10 requests per minute

### Rate Limit Headers
```http
X-RateLimit-Limit: 1000
X-RateLimit-Remaining: 999
X-RateLimit-Reset: 1642262400
X-RateLimit-RetryAfter: 3600
```

## 📝 Examples

### Complete URL Shortening Workflow

#### 1. Register a User
```bash
curl -X POST https://localhost:5280/api/users/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "john@example.com",
    "name": "John Doe",
    "password": "SecurePass123!"
  }'
```

#### 2. Login
```bash
curl -X POST https://localhost:5280/api/users/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "john@example.com",
    "password": "SecurePass123!"
  }'
```

#### 3. Create Short URL
```bash
curl -X POST https://localhost:5280/api/urls \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <jwt_token>" \
  -d '{
    "originalUrl": "https://www.example.com/very/long/url",
    "title": "My Example URL",
    "customShortCode": "example"
  }'
```

#### 4. Access Short URL
```bash
curl -L https://localhost:5280/example
```

#### 5. Get URL Analytics
```bash
curl -X GET https://localhost:5280/api/urls/analytics/example \
  -H "Authorization: Bearer <jwt_token>"
```

### JavaScript/Fetch Examples

#### Create Short URL
```javascript
const response = await fetch('https://localhost:5280/api/urls', {
  method: 'POST',
  headers: {
    'Content-Type': 'application/json',
    'Authorization': `Bearer ${token}`
  },
  body: JSON.stringify({
    originalUrl: 'https://www.example.com/long-url',
    title: 'My URL',
    customShortCode: 'myurl'
  })
});

const result = await response.json();
console.log(result.data.shortUrl); // https://localhost:5280/myurl
```

#### Get User URLs
```javascript
const response = await fetch('https://localhost:5280/api/urls/user/123', {
  headers: {
    'Authorization': `Bearer ${token}`
  }
});

const result = await response.json();
console.log(result.data); // Array of user's URLs
```

## 🧪 Testing

### Swagger UI
Interactive API documentation is available at:
- **URL Service**: `https://localhost:5001`
- **User Service**: `https://localhost:5101`
- **API Gateway**: `https://localhost:5280/swagger`

### Health Check Endpoints
```bash
# Check all services
curl https://localhost:5001/health  # URL Service
curl https://localhost:5101/health  # User Service
curl https://localhost:5280/health  # API Gateway
```

### Postman Collection
A comprehensive Postman collection is available with:
- Pre-configured requests for all endpoints
- Environment variables for different deployment stages
- Automated tests for response validation
- Authentication token management

### Integration Tests
```bash
# Run integration tests
dotnet test URLShortener.Integration.Tests
```

## 🔧 Development Tools

### API Documentation
- **Swagger UI**: Interactive API explorer
- **OpenAPI Specification**: Machine-readable API definition
- **Postman Collection**: Ready-to-use API testing collection

### Monitoring
- **Health Checks**: Service availability monitoring
- **Structured Logging**: Comprehensive request/response logging
- **Performance Metrics**: Response time and throughput monitoring

### Security
- **HTTPS**: All endpoints require secure connections
- **CORS**: Configured for cross-origin requests
- **Input Validation**: Comprehensive request validation
- **Rate Limiting**: Protection against abuse

---

*This API documentation provides comprehensive information about all available endpoints, request/response formats, and usage examples. For the latest updates and interactive testing, visit the Swagger UI at your service endpoints.*