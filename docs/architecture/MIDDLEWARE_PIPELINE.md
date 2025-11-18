# 🔄 Middleware Pipeline Architecture

## 📋 **Overview**

The BrandIntelle API uses a carefully orchestrated middleware pipeline to ensure **security**, **performance**, and **reliability**. Each middleware has a specific purpose and order of execution.

---

## 🎯 **Critical Middleware Order**

The order of middleware is **CRUCIAL** for proper functionality. Here's the exact execution order:

```mermaid
flowchart TD
    A[🌐 Client Request] --> B[🔒 HTTPS Redirect]
    B --> C[🌍 CORS Policy]
    C --> D[🔐 Authentication]
    D --> E[✅ Authorization]
    E --> F[🛡️ Authorization Middleware]
    F --> G[⚡ Rate Limiting]
    G --> H[🔄 Request Deduplication]
    H --> I[🎯 Controller Action]
    I --> J[📊 API Monitoring]
    J --> K[📤 Response]
    
    style F fill:#e1f5fe
    style G fill:#fff3e0
    style H fill:#f3e5f5
    style J fill:#e8f5e8
```

---

## 🛡️ **Middleware Components**

### **1. HTTPS Redirection**
```csharp
app.UseHttpsRedirection();
```
- **Purpose**: Forces HTTPS for all requests
- **Security**: Prevents man-in-the-middle attacks
- **Order**: Must be first for security

### **2. CORS Policy**
```csharp
app.UseCors("AllowAll");
```
- **Purpose**: Handles cross-origin requests
- **Configuration**: Allows all origins in development
- **Order**: Early in pipeline for preflight requests

### **3. Authentication**
```csharp
app.UseAuthentication();
```
- **Purpose**: Validates JWT tokens and sets user identity
- **Framework**: ASP.NET Core built-in authentication
- **Order**: Before authorization checks

### **4. Authorization**
```csharp
app.UseAuthorization();
```
- **Purpose**: Framework-level authorization checks
- **Framework**: ASP.NET Core built-in authorization
- **Order**: After authentication, before custom middleware

### **5. 🛡️ Authorization Middleware (Custom)**
```csharp
app.UseMiddleware<AuthorizationMiddleware>();
```
- **Purpose**: 
  - Custom authentication logic (JWT + Third-party)
  - User rights management (Redis caching)
  - API monitoring and logging
  - Sets `context.Items` for downstream middleware
- **Critical**: **MUST BE FIRST** custom middleware
- **Dependencies**: None (sets context for others)

### **6. ⚡ Rate Limiting Middleware**
```csharp
app.UseMiddleware<RateLimitingMiddleware>();
```
- **Purpose**: 
  - Prevents API abuse and rapid-fire requests
  - Protects against DDoS attacks
  - Ensures fair usage across users
- **Dependencies**: Requires `context.Items` from AuthorizationMiddleware
- **Order**: After auth context is set

### **7. 🔄 Request Deduplication Middleware**
```csharp
app.UseMiddleware<RequestDeduplicationMiddleware>();
```
- **Purpose**: 
  - Prevents duplicate request processing
  - Caches responses for identical requests
  - Eliminates UI double-click issues
- **Dependencies**: Requires `context.Items` from AuthorizationMiddleware
- **Order**: After rate limiting

### **8. 🎯 Controller Actions**
```csharp
app.MapControllers();
```
- **Purpose**: Executes business logic
- **Framework**: ASP.NET Core MVC
- **Order**: Final destination for requests

---

## 🔗 **Context.Items Flow**

### **Critical Dependency Chain**

```mermaid
sequenceDiagram
    participant Client
    participant Auth as AuthorizationMiddleware
    participant Rate as RateLimitingMiddleware
    participant Dedup as RequestDeduplicationMiddleware
    participant Controller
    
    Client->>Auth: Request
    Auth->>Auth: Set context.Items["UserId"]
    Auth->>Auth: Set context.Items["UserCode"]
    Auth->>Auth: Set context.Items["DepartmentRights"]
    Auth->>Rate: Request + Context
    Rate->>Rate: Use context.Items["UserId"] for rate limiting
    Rate->>Dedup: Request + Context
    Dedup->>Dedup: Use context.Items["UserCode"] for deduplication
    Dedup->>Controller: Request + Context
    Controller->>Client: Response
```

### **Context Items Set by AuthorizationMiddleware**

| Key | Type | Purpose | Used By |
|-----|------|---------|---------|
| `UserId` | `string` | User database ID | Rate Limiting, Deduplication, Controllers |
| `UserCode` | `string` | User business code | Rate Limiting, Deduplication, Redis keys |
| `AppCode` | `string` | Application code | Redis keys, Third-party validation |
| `DepartmentRights` | `List<int>` | User department access | Controllers, Business logic |
| `BrandRights` | `List<int>` | User brand access | Controllers, Business logic |
| `ActivityRights` | `List<int>` | User activity access | Controllers, Business logic |
| `SourceTypeToken` | `string` | BI system token | Third-party validation |

---

## ⚠️ **Critical Order Requirements**

### **❌ WRONG Order (Will Cause Errors)**
```csharp
// DON'T DO THIS - Rate limiting before auth context
app.UseMiddleware<RateLimitingMiddleware>();        // ❌ No context.Items yet
app.UseMiddleware<AuthorizationMiddleware>();       // Sets context.Items too late
```

### **✅ CORRECT Order**
```csharp
// DO THIS - Auth context first, then dependent middleware
app.UseMiddleware<AuthorizationMiddleware>();       // ✅ Sets context.Items
app.UseMiddleware<RateLimitingMiddleware>();        // ✅ Uses context.Items
app.UseMiddleware<RequestDeduplicationMiddleware>(); // ✅ Uses context.Items
```

---

## 🚀 **Performance Optimizations**

### **1. Early Exit Strategies**
- **Health Checks**: Skip all middleware for `/health` endpoints
- **Static Files**: Skip auth for static resources
- **Swagger**: Skip rate limiting for documentation

### **2. Async Processing**
- All middleware uses `async/await` patterns
- Non-blocking I/O operations
- Proper cancellation token support

### **3. Memory Efficiency**
- Connection pooling for database operations
- Redis caching for user rights
- Memory cache for rate limiting counters

---

## 🔧 **Configuration Options**

### **Rate Limiting Configuration**
```csharp
private readonly Dictionary<string, RateLimitConfig> _rateLimits = new()
{
    { "/api/auth/login", new RateLimitConfig { MaxRequests = 10, WindowMinutes = 1, MaxConcurrent = 2 } },
    { "/api/monitoring", new RateLimitConfig { MaxRequests = 200, WindowMinutes = 1, MaxConcurrent = 10 } },
    { "default", new RateLimitConfig { MaxRequests = 500, WindowMinutes = 1, MaxConcurrent = 20 } }
};
```

### **Request Deduplication Configuration**
```csharp
private readonly HashSet<string> _protectedEndpoints = new(StringComparer.OrdinalIgnoreCase)
{
    "/api/auth/login",
    "/api/auth/logout",
    "/api/auth/refresh",
    "/api/auth/changepassword"
};
```

---

## 🐛 **Common Issues & Solutions**

### **Issue 1: "context.Items is null"**
**Cause**: Rate limiting middleware running before AuthorizationMiddleware
**Solution**: Ensure AuthorizationMiddleware is first in custom middleware chain

### **Issue 2: "User not found in rate limiting"**
**Cause**: Anonymous endpoints not handled properly
**Solution**: Use IP-based fallback when `context.Items` is empty

### **Issue 3: "Duplicate request not detected"**
**Cause**: Request fingerprint not unique enough
**Solution**: Include request body and headers in fingerprint generation

---

## 📊 **Monitoring & Metrics**

### **Middleware Performance Metrics**
- Request processing time per middleware
- Rate limiting hit rates
- Deduplication cache hit rates
- Authentication success/failure rates

### **Health Check Integration**
```csharp
// Middleware health checks
app.MapHealthChecks("/health/middleware", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("middleware")
});
```

---

## 🎯 **Best Practices**

### **✅ DO**
- Keep middleware order consistent across environments
- Use `context.Items` for sharing data between middleware
- Implement proper error handling in each middleware
- Log important events for debugging
- Use async patterns throughout

### **❌ DON'T**
- Change middleware order without understanding dependencies
- Store large objects in `context.Items`
- Block threads with synchronous operations
- Skip error handling in middleware
- Ignore performance implications

---

## 🔍 **Debugging Tips**

### **1. Middleware Execution Tracing**
```csharp
// Add logging to see middleware execution order
_logger.LogInformation("Executing {MiddlewareName} for {Path}", 
    nameof(RateLimitingMiddleware), context.Request.Path);
```

### **2. Context Items Inspection**
```csharp
// Debug context.Items contents
foreach (var item in context.Items)
{
    _logger.LogDebug("Context Item: {Key} = {Value}", item.Key, item.Value);
}
```

### **3. Request Flow Visualization**
Use the monitoring dashboard to visualize request flow through middleware pipeline.

---

**🎉 The middleware pipeline is the backbone of BrandIntelle API's security and performance!**
