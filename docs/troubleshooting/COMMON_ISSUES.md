# 🛠️ Common Issues & Solutions

## 📋 **Overview**

This guide covers the most common issues you might encounter with the BrandIntelle API and their solutions. Issues are organized by category for quick resolution.

---

## 🚨 **Critical Issues (Immediate Action Required)**

### **Issue 1: "Context is in use" Database Error**

#### **Symptoms**
```
System.InvalidOperationException: A second operation started on this context before a previous operation completed.
```

#### **Root Cause**
Multiple threads trying to use the same DbContext instance simultaneously.

#### **✅ Solution**
```csharp
// ✅ FIXED: Using DbContextPool with proper async patterns
services.AddDbContextPool<ApplicationDbContext>(options => {
    options.UseSqlServer(connectionString);
}, poolSize: 128);

// ✅ FIXED: Repository uses AsNoTracking for read operations
public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> expression)
{
    return await _dbSet.AsNoTracking().Where(expression).ToListAsync();
}
```

#### **Prevention**
- ✅ Use `DbContextPool` instead of `AddDbContext`
- ✅ Use `AsNoTracking()` for read-only operations
- ✅ Ensure proper async/await patterns
- ✅ Don't share DbContext across threads

---

### **Issue 2: 100% CPU Usage from Multiple Login Attempts**

#### **Symptoms**
- CPU usage spikes to 100%
- Application becomes unresponsive
- Multiple identical login requests in logs

#### **Root Cause**
UI double-clicks or automated tools sending rapid requests without rate limiting.

#### **✅ Solution**
```csharp
// ✅ FIXED: Rate limiting prevents abuse
{ "/api/auth/login", new RateLimitConfig { MaxRequests = 10, WindowMinutes = 1, MaxConcurrent = 2 } }

// ✅ FIXED: Request deduplication prevents duplicate processing
protected endpoints: ["/api/auth/login", "/api/auth/logout", "/api/auth/refresh"]
```

#### **Prevention**
- ✅ Rate limiting middleware active
- ✅ Request deduplication middleware active
- ✅ Proper middleware order maintained
- ✅ Generous limits for genuine users

---

### **Issue 3: "Authorization header is missing" for Valid Requests**

#### **Symptoms**
```json
{"Success":false,"Message":"Authorization header is missing","Data":null,"Errors":[],"StatusCode":401}
```

#### **Root Cause**
Missing or malformed JWT token in request headers.

#### **✅ Solution**
```bash
# ✅ Correct header format
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

# ✅ For third-party calls
source-type: 2
pair-code: YOUR_PRODUCT_CODE
secret-key: YOUR_SECRET_KEY
```

#### **Prevention**
- ✅ Always include `Authorization: Bearer <token>` for internal calls
- ✅ Use `source-type: 2` with `pair-code` and `secret-key` for third-party calls
- ✅ Check token expiration before making requests

---

## 🔧 **Middleware Issues**

### **Issue 4: context.Items is null in Rate Limiting**

#### **Symptoms**
```
NullReferenceException: Object reference not set to an instance of an object.
context.Items["UserId"] returns null
```

#### **Root Cause**
Rate limiting middleware running before AuthorizationMiddleware sets context.Items.

#### **✅ Solution**
```csharp
// ✅ FIXED: Correct middleware order
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AuthorizationMiddleware>();      // Sets context.Items FIRST
app.UseMiddleware<RateLimitingMiddleware>();       // Uses context.Items
app.UseMiddleware<RequestDeduplicationMiddleware>(); // Uses context.Items
```

#### **Prevention**
- ✅ Always place AuthorizationMiddleware first in custom middleware chain
- ✅ Use null-safe access: `context.Items?["UserId"]?.ToString()`
- ✅ Provide IP-based fallback for anonymous requests

---

### **Issue 5: Rate Limiting Blocking Genuine Users**

#### **Symptoms**
- Legitimate users getting HTTP 429 (Too Many Requests)
- Normal business operations being blocked

#### **Root Cause**
Rate limits set too low for normal usage patterns.

#### **✅ Solution**
```csharp
// ✅ FIXED: Generous limits for genuine users
{ "/api/auth/login", new RateLimitConfig { MaxRequests = 10, WindowMinutes = 1, MaxConcurrent = 2 } },
{ "default", new RateLimitConfig { MaxRequests = 500, WindowMinutes = 1, MaxConcurrent = 20 } }
```

#### **Prevention**
- ✅ Set generous limits for normal operations
- ✅ Use user-specific rate limiting (not just IP-based)
- ✅ Monitor rate limit hit rates
- ✅ Adjust limits based on usage patterns

---

## 🗄️ **Database Issues**

### **Issue 6: Invalid object name 'ApiCallLog'**

#### **Symptoms**
```
Microsoft.Data.SqlClient.SqlException: Invalid object name 'ApiCallLog'.
```

#### **Root Cause**
Missing database tables for monitoring functionality.

#### **✅ Solution**
```sql
-- ✅ Run the table creation script
-- File: scripts/create-monitoring-tables.sql

CREATE TABLE [dbo].[ApiCallLog] (
    [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Endpoint] nvarchar(500) NOT NULL,
    [Method] nvarchar(10) NOT NULL,
    [StatusCode] int NOT NULL,
    [ResponseTimeMs] bigint NOT NULL,
    [Timestamp] datetime2(7) NOT NULL DEFAULT GETUTCDATE(),
    -- ... other columns
);
```

#### **Prevention**
- ✅ Run database migration scripts after deployment
- ✅ Check table existence before using monitoring features
- ✅ Use proper Entity Framework migrations

---

### **Issue 7: Connection String Issues**

#### **Symptoms**
- "Cannot open database" errors
- "Login failed for user" errors
- Timeout errors

#### **Root Cause**
Incorrect connection string configuration.

#### **✅ Solution**
```json
// ✅ Development (Trusted Connection)
"DefaultConnection": "Server=localhost;Database=BrandIntelle;Trusted_Connection=true;TrustServerCertificate=true;"

// ✅ Production (SQL Authentication)
"DefaultConnection": "Server=your-server;Database=BrandIntelle;User Id=your-user;Password=your-password;TrustServerCertificate=true;"

// ✅ Docker (Host Access)
"DefaultConnection": "Server=host.docker.internal;Database=BrandIntelle;Trusted_Connection=true;TrustServerCertificate=true;"
```

#### **Prevention**
- ✅ Test connection strings before deployment
- ✅ Use different connection strings per environment
- ✅ Enable `TrustServerCertificate=true` for development

---

## 🔴 **Redis Issues**

### **Issue 8: Redis Connection Failed**

#### **Symptoms**
```
StackExchange.Redis.RedisConnectionException: No connection is available to service this operation
```

#### **Root Cause**
Redis server not running or incorrect connection configuration.

#### **✅ Solution**
```bash
# ✅ Check if Redis is running
docker ps | grep redis

# ✅ Start Redis if not running
docker run -d --name redis-server -p 6379:6379 redis:latest

# ✅ Test Redis connection
docker exec -it redis-server redis-cli ping
# Expected: PONG
```

#### **Prevention**
- ✅ Ensure Redis container starts with API
- ✅ Use `--restart unless-stopped` for Redis container
- ✅ Monitor Redis health in production

---

### **Issue 9: User Rights Not Cached**

#### **Symptoms**
- Slow login performance
- Database queries for every request
- Redis keys not found

#### **Root Cause**
Redis caching not working properly or keys expiring too quickly.

#### **✅ Solution**
```bash
# ✅ Check if user rights are cached
redis-cli keys "BrandIntelle:UserRights:*"

# ✅ Check specific user rights
redis-cli hgetall "BrandIntelle:UserRights:user123:app456"

# ✅ Monitor cache operations
redis-cli monitor | grep UserRights
```

#### **Prevention**
- ✅ Set appropriate expiration times (1-2 hours)
- ✅ Monitor cache hit/miss ratios
- ✅ Implement cache warming strategies

---

## 🔐 **Authentication Issues**

### **Issue 10: JWT Token Expired**

#### **Symptoms**
```json
{"Success":false,"Message":"Token has expired","Data":null,"Errors":[],"StatusCode":401}
```

#### **Root Cause**
JWT token has exceeded its expiration time.

#### **✅ Solution**
```csharp
// ✅ Use refresh token to get new access token
POST /api/auth/refresh
{
    "refreshToken": "your-refresh-token"
}

// ✅ Or login again
POST /api/auth/login
{
    "username": "your-username",
    "password": "your-password"
}
```

#### **Prevention**
- ✅ Implement automatic token refresh in client
- ✅ Monitor token expiration times
- ✅ Use appropriate token lifetimes (15-30 minutes for access tokens)

---

### **Issue 11: Third-Party Authentication Failed**

#### **Symptoms**
```json
{"Success":false,"Message":"Invalid product code or secret key","Data":null,"Errors":[],"StatusCode":401}
```

#### **Root Cause**
Incorrect third-party authentication headers.

#### **✅ Solution**
```bash
# ✅ Correct third-party headers
source-type: 2
pair-code: YOUR_VALID_PRODUCT_CODE
secret-key: YOUR_VALID_SECRET_KEY

# ✅ For BI system calls, also include:
user-code: USER_BUSINESS_CODE
app-code: APPLICATION_CODE
source-type-token: BI
```

#### **Prevention**
- ✅ Verify product codes in Admin_ProductMaster table
- ✅ Ensure secret keys match database values
- ✅ Use correct header names (case-sensitive)

---

## 🚀 **Performance Issues**

### **Issue 12: Slow API Response Times**

#### **Symptoms**
- API responses taking > 2 seconds
- High database CPU usage
- Memory leaks

#### **Root Cause**
Inefficient database queries or missing optimizations.

#### **✅ Solution**
```csharp
// ✅ Use AsNoTracking for read operations
return await _dbSet.AsNoTracking().Where(expression).ToListAsync();

// ✅ Use connection pooling
services.AddDbContextPool<ApplicationDbContext>(options => {
    options.UseSqlServer(connectionString);
}, poolSize: 128);

// ✅ Cache frequently accessed data
await _cacheService.SetUserRightsAsync(userCode, appCode, userRights);
```

#### **Prevention**
- ✅ Monitor API response times
- ✅ Use database indexing for frequently queried columns
- ✅ Implement proper caching strategies
- ✅ Use async/await patterns consistently

---

### **Issue 13: Memory Leaks**

#### **Symptoms**
- Increasing memory usage over time
- OutOfMemoryException errors
- Application crashes

#### **Root Cause**
Improper disposal of resources or memory-intensive operations.

#### **✅ Solution**
```csharp
// ✅ Use using statements for disposable resources
using var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

// ✅ Implement proper async disposal
await using var stream = new MemoryStream();

// ✅ Use connection pooling to reuse connections
services.AddDbContextPool<ApplicationDbContext>();
```

#### **Prevention**
- ✅ Monitor memory usage in production
- ✅ Use proper disposal patterns
- ✅ Implement health checks for memory usage
- ✅ Use profiling tools to identify memory leaks

---

## 🐳 **Docker Issues**

### **Issue 14: Docker Container Won't Start**

#### **Symptoms**
```
docker: Error response from daemon: driver failed programming external connectivity
```

#### **Root Cause**
Port conflicts or Docker daemon issues.

#### **✅ Solution**
```bash
# ✅ Check port usage
netstat -ano | findstr :7000

# ✅ Kill process using port
taskkill /PID <PID> /F

# ✅ Use different port
docker run -p 7001:8080 brandintelle-api

# ✅ Restart Docker Desktop
# Close Docker Desktop completely and restart as Administrator
```

#### **Prevention**
- ✅ Use unique ports for each service
- ✅ Check port availability before starting containers
- ✅ Use docker-compose for multi-service orchestration

---

### **Issue 15: Cannot Connect to Redis from API Container**

#### **Symptoms**
- API can connect to Redis locally but not from container
- Connection timeout errors in container logs

#### **Root Cause**
Network connectivity issues between containers.

#### **✅ Solution**
```yaml
# ✅ Use docker-compose networking
version: '3.8'
services:
  brandintelle-api:
    environment:
      - Redis__ConnectionString=redis:6379
    depends_on:
      - redis
    networks:
      - brandintelle-network
  
  redis:
    networks:
      - brandintelle-network

networks:
  brandintelle-network:
    driver: bridge
```

#### **Prevention**
- ✅ Use docker-compose for service orchestration
- ✅ Use service names for inter-container communication
- ✅ Test network connectivity between containers

---

## 📊 **Monitoring Issues**

### **Issue 16: Monitoring Dashboard Not Loading**

#### **Symptoms**
- Dashboard shows "Loading..." indefinitely
- API calls return empty data
- JavaScript console errors

#### **Root Cause**
Missing monitoring data or API endpoint issues.

#### **✅ Solution**
```bash
# ✅ Check if monitoring tables exist
SELECT * FROM ApiCallLog;
SELECT * FROM ApiMetricsSummary;

# ✅ Check API endpoints
curl https://localhost:7000/api/monitoring/calls

# ✅ Check browser console for errors
# Open Developer Tools > Console
```

#### **Prevention**
- ✅ Ensure monitoring tables are created
- ✅ Verify API endpoints are working
- ✅ Check CORS configuration for dashboard

---

## 🔍 **Debugging Tips**

### **General Debugging Process**

1. **Check Logs First**
   ```bash
   # API logs
   docker logs brandintelle-api
   
   # Redis logs
   docker logs redis-server
   
   # System logs (Windows)
   Get-EventLog -LogName Application -Source "BrandIntelle API"
   ```

2. **Verify Service Status**
   ```bash
   # Check running containers
   docker ps
   
   # Check API health
   curl https://localhost:7000/health
   
   # Check Redis connection
   redis-cli ping
   ```

3. **Test Individual Components**
   ```bash
   # Test database connection
   sqlcmd -S localhost -E -Q "SELECT 1"
   
   # Test Redis connection
   redis-cli -h localhost -p 6379 ping
   
   # Test API endpoint
   curl -X POST https://localhost:7000/api/auth/login
   ```

4. **Monitor Resource Usage**
   ```bash
   # Docker stats
   docker stats
   
   # System resources
   Get-Counter "\Processor(_Total)\% Processor Time"
   Get-Counter "\Memory\Available MBytes"
   ```

### **Logging Configuration**

```json
// appsettings.json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "System": "Warning",
        "Microsoft.EntityFrameworkCore": "Information"
      }
    },
    "WriteTo": [
      {
        "Name": "Console"
      },
      {
        "Name": "File",
        "Args": {
          "path": "logs/brandintelle-api-.txt",
          "rollingInterval": "Day"
        }
      }
    ]
  }
}
```

---

## 🆘 **Emergency Procedures**

### **When API is Completely Down**

1. **Immediate Actions**
   ```bash
   # Check if containers are running
   docker ps -a
   
   # Restart all services
   docker-compose down
   docker-compose up -d
   
   # Check logs for errors
   docker-compose logs -f
   ```

2. **If Database is Unreachable**
   ```bash
   # Check SQL Server status
   sqlcmd -S localhost -E -Q "SELECT @@VERSION"
   
   # Restart SQL Server service (Windows)
   net stop MSSQLSERVER
   net start MSSQLSERVER
   ```

3. **If Redis is Down**
   ```bash
   # Restart Redis container
   docker restart redis-server
   
   # Or start new Redis instance
   docker run -d --name redis-backup -p 6380:6379 redis:latest
   ```

### **Data Recovery Procedures**

1. **Database Backup Recovery**
   ```sql
   -- Restore from backup
   RESTORE DATABASE BrandIntelle FROM DISK = 'C:\Backup\BrandIntelle.bak'
   WITH REPLACE, RECOVERY;
   ```

2. **Redis Data Recovery**
   ```bash
   # Restore from RDB file
   docker run -v /backup:/data redis:latest redis-server --dbfilename backup.rdb
   ```

---

## 📞 **Getting Help**

### **Before Asking for Help**

1. ✅ Check this troubleshooting guide
2. ✅ Review relevant logs
3. ✅ Test individual components
4. ✅ Document steps to reproduce the issue

### **Information to Include**

- **Error Message**: Exact error text and stack trace
- **Environment**: Development/Production, OS version, Docker version
- **Steps to Reproduce**: Detailed steps that cause the issue
- **Logs**: Relevant log entries (sanitize sensitive data)
- **Configuration**: Relevant configuration files (sanitize passwords)

### **Escalation Path**

1. **Level 1**: Check documentation and common issues
2. **Level 2**: Review system logs and monitoring data
3. **Level 3**: Contact development team with detailed information

---

**🛠️ Most issues can be resolved quickly with the right approach. When in doubt, check the logs first!**
