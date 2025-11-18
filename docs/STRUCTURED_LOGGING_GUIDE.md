# 📝 Structured Logging Guide

## 📋 **Overview**

This guide explains the structured logging format implemented in BrandIntelle API and how to use it consistently across the application.

---

## 🎯 **Log Format Structure**

### **Format Pattern:**
```
[YYYY-MM-DD] [HH:mm:ss] [Level]: Method/Operation Started/Completed
```

### **Examples:**
```
[2025-08-22] [17:05:43] [Information]: GetDMSStorageSetting Started 
 
[2025-08-22] [17:05:43] [Information]: GetDMSStorageSetting Completed 
 
[2025-08-22] [17:07:34] [Information]: User Login Started 
 
[2025-08-22] [17:07:35] [Information]: User Login Completed 
```

---

## 🔧 **Configuration**

### **Serilog Configuration (appsettings.json):**
```json
{
  "Serilog": {
    "Using": [ "Serilog.Sinks.Console", "Serilog.Sinks.File" ],
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "System": "Warning",
        "Microsoft.EntityFrameworkCore": "Warning"
      }
    },
    "WriteTo": [
      { 
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:yyyy-MM-dd}] [{Timestamp:HH:mm:ss}] [{Level}]: {Message:lj}{NewLine}{Exception}"
        }
      },
      {
        "Name": "File",
        "Args": {
          "path": "logs/log-.txt",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 7,
          "outputTemplate": "[{Timestamp:yyyy-MM-dd}] [{Timestamp:HH:mm:ss}] [{Level}]: {Message:lj} {NewLine}{NewLine}{Exception}"
        }
      }
    ]
  }
}
```

**Key Features:**
- ✅ **Date in brackets**: `[2025-08-22]`
- ✅ **Time in brackets**: `[17:05:43]`
- ✅ **Level in brackets**: `[Information]`
- ✅ **Colon after level**: `[Information]:`
- ✅ **Double newline spacing** between log entries in files
- ✅ **Single newline** for console output

---

## 📊 **Logging Patterns**

### **1. Method Entry/Exit Pattern**

```csharp
public async Task<SomeResponse> SomeMethod(SomeRequest request)
{
    _logger.LogInformation("SomeMethod Started");
    
    try
    {
        // Method logic here
        var result = await ProcessSomething(request);
        
        _logger.LogInformation("SomeMethod Completed");
        return result;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "SomeMethod Failed");
        throw;
    }
}
```

### **2. With Parameters Pattern**

```csharp
public async Task<LoginResponse> LoginAsync(LoginRequest request)
{
    _logger.LogInformation("User Login Started for UserCode: {UserCode}", request.Username);
    
    try
    {
        // Login logic here
        var response = await ProcessLogin(request);
        
        _logger.LogInformation("User Login Completed for UserCode: {UserCode}", request.Username);
        return response;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "User Login Failed for UserCode: {UserCode}", request.Username);
        throw;
    }
}
```

### **3. Database Operations Pattern**

```csharp
public async Task<List<User>> GetUsersAsync()
{
    _logger.LogInformation("GetUsers Database Query Started");
    
    try
    {
        var users = await _context.Users.ToListAsync();
        
        _logger.LogInformation("GetUsers Database Query Completed - Count: {Count}", users.Count);
        return users;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "GetUsers Database Query Failed");
        throw;
    }
}
```

### **4. API Controller Pattern**

```csharp
[HttpGet("users")]
public async Task<IActionResult> GetUsers()
{
    _logger.LogInformation("GetUsers API Started");
    
    try
    {
        var users = await _userService.GetUsersAsync();
        
        _logger.LogInformation("GetUsers API Completed");
        return Ok(CommonResponse<List<User>>.SuccessResult(users));
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "GetUsers API Failed");
        return StatusCode(500, CommonResponse<object>.ErrorResult("Internal server error", 500));
    }
}
```

---

## 🎯 **Log Levels**

### **Information**
- Method start/completion
- Successful operations
- Important business events

```csharp
_logger.LogInformation("User Registration Started");
_logger.LogInformation("Email Sent Successfully to {Email}", email);
```

### **Warning**
- Recoverable errors
- Validation failures
- Performance issues

```csharp
_logger.LogWarning("User {UserCode} attempted invalid login", userCode);
_logger.LogWarning("Rate limit approaching for IP: {IP}", ipAddress);
```

### **Error**
- Exceptions
- Failed operations
- System errors

```csharp
_logger.LogError(ex, "Database Connection Failed");
_logger.LogError(ex, "Payment Processing Failed for Order: {OrderId}", orderId);
```

### **Debug**
- Detailed diagnostic information
- Variable values
- Flow control

```csharp
_logger.LogDebug("Processing user rights for ProfileId: {ProfileId}", profileId);
_logger.LogDebug("Cache hit for key: {CacheKey}", cacheKey);
```

---

## 📝 **Naming Conventions**

### **Method Names in Logs**
- Use **PascalCase** for method names
- Be **descriptive** and **consistent**
- Include **context** when helpful

**Examples:**
```csharp
// ✅ Good
_logger.LogInformation("User Login Started");
_logger.LogInformation("GetDMSStorageSetting Started");
_logger.LogInformation("ProcessPayment Started");
_logger.LogInformation("SendNotificationEmail Started");

// ❌ Bad
_logger.LogInformation("login started");
_logger.LogInformation("Getting DMS settings");
_logger.LogInformation("Starting payment process");
```

### **Parameter Logging**
- Use **structured logging** with placeholders
- Include **relevant identifiers**
- **Sanitize sensitive data**

**Examples:**
```csharp
// ✅ Good
_logger.LogInformation("User Login Started for UserCode: {UserCode}", request.Username);
_logger.LogInformation("Order Processing Started for OrderId: {OrderId}", orderId);

// ❌ Bad (sensitive data)
_logger.LogInformation("User Login Started with Password: {Password}", request.Password);

// ❌ Bad (string concatenation)
_logger.LogInformation("User Login Started for UserCode: " + request.Username);
```

---

## 🔍 **Log Analysis**

### **Sample Log Output:**
```
[2025-08-22] [17:05:43] [Information]: BrandIntelle API Startup Started 
 
[2025-08-22] [17:05:44] [Information]: BrandIntelle API Startup Completed 
 
[2025-08-22] [17:06:15] [Information]: User Login Started for UserCode: john.doe 
 
[2025-08-22] [17:06:16] [Information]: GetUserModuleRights Started for ProfileId: 123 
 
[2025-08-22] [17:06:16] [Information]: GetUserModuleRights Completed for ProfileId: 123 
 
[2025-08-22] [17:06:16] [Information]: User Login Completed for UserCode: john.doe 
 
[2025-08-22] [17:07:30] [Warning]: Rate limit approaching for User: john.doe 
 
[2025-08-22] [17:08:45] [Error]: Database Connection Failed 
Microsoft.Data.SqlClient.SqlException: Timeout expired...
```

### **Benefits:**
- ✅ **Easy to read** and parse
- ✅ **Consistent formatting** across all logs
- ✅ **Clear operation boundaries** (Started/Completed)
- ✅ **Proper spacing** for visual separation
- ✅ **Structured data** for log analysis tools

---

## 🛠️ **Implementation Examples**

### **AuthController Example:**
```csharp
[HttpPost("login")]
public async Task<IActionResult> Login([FromBody] LoginRequest request)
{
    _logger.LogInformation("User Login API Started");
    
    try
    {
        var response = await _authService.LoginAsync(request);
        
        _logger.LogInformation("User Login API Completed");
        return Ok(CommonResponse<LoginResponse>.SuccessResult(response));
    }
    catch (UnauthorizedAccessException ex)
    {
        _logger.LogWarning(ex, "User Login API Failed - Unauthorized");
        return Unauthorized(CommonResponse<object>.ErrorResult("Invalid credentials", 401));
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "User Login API Failed");
        return StatusCode(500, CommonResponse<object>.ErrorResult("Internal server error", 500));
    }
}
```

### **Service Layer Example:**
```csharp
public async Task<UserRights> GetUserRightsAsync(string userCode)
{
    _logger.LogInformation("GetUserRights Started for UserCode: {UserCode}", userCode);
    
    try
    {
        // Check cache first
        var cachedRights = await _cacheService.GetUserRightsAsync(userCode);
        if (cachedRights != null)
        {
            _logger.LogInformation("GetUserRights Cache Hit for UserCode: {UserCode}", userCode);
            _logger.LogInformation("GetUserRights Completed for UserCode: {UserCode}", userCode);
            return cachedRights;
        }
        
        // Get from database
        var rights = await _repository.GetUserRightsAsync(userCode);
        
        // Cache the result
        await _cacheService.SetUserRightsAsync(userCode, rights);
        
        _logger.LogInformation("GetUserRights Completed for UserCode: {UserCode}", userCode);
        return rights;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "GetUserRights Failed for UserCode: {UserCode}", userCode);
        throw;
    }
}
```

---

## 🎯 **Best Practices**

### **✅ DO:**
1. **Always log method entry and exit** for important operations
2. **Use structured logging** with placeholders `{Parameter}`
3. **Include relevant context** (UserCode, OrderId, etc.)
4. **Use consistent naming** (PascalCase for methods)
5. **Log at appropriate levels** (Info, Warning, Error)
6. **Include exception details** in error logs

### **❌ DON'T:**
1. **Log sensitive information** (passwords, tokens, personal data)
2. **Use string concatenation** in log messages
3. **Log too verbosely** in production (avoid Debug level)
4. **Forget to log exceptions** properly
5. **Use inconsistent formatting**
6. **Log without context** (who, what, when)

---

## 📊 **Monitoring Integration**

The structured logging format integrates well with:

- **Application Insights** - Azure monitoring
- **ELK Stack** - Elasticsearch, Logstash, Kibana
- **Splunk** - Enterprise log analysis
- **Grafana** - Visualization and alerting
- **Custom dashboards** - Parse structured format easily

---

**🎉 Consistent, structured logging makes debugging and monitoring much easier!**
