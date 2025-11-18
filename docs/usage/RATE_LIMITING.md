# ⚡ Rate Limiting Guide

## 📋 **Overview**

The BrandIntelle API implements intelligent rate limiting to **prevent abuse**, **ensure fair usage**, and **maintain system stability**. This guide explains how rate limiting works and how to work within the limits.

---

## 🎯 **Why Rate Limiting?**

### **Problems Solved**
- 🛡️ **Prevents API Abuse** - Stops malicious automated attacks
- ⚡ **Eliminates CPU Spikes** - No more 100% CPU from rapid requests
- 🔄 **Stops UI Double-Clicks** - Prevents duplicate processing from impatient users
- 📊 **Ensures Fair Usage** - Guarantees resources for all legitimate users
- 🚀 **Maintains Performance** - Keeps API responsive under load

### **User Experience Benefits**
- ✅ **Faster Response Times** - System resources protected from abuse
- ✅ **Reliable Service** - No more application crashes from overload
- ✅ **Predictable Performance** - Consistent API behavior
- ✅ **Fair Access** - No single user can monopolize resources

---

## 📊 **Rate Limit Configuration**

### **Current Limits (Generous for Genuine Users)**

| Endpoint | Max Requests | Time Window | Max Concurrent | Purpose |
|----------|-------------|-------------|----------------|---------|
| **Login API** | 10 requests | 1 minute | 2 concurrent | Prevent brute force attacks |
| **Token Refresh** | 30 requests | 1 minute | 3 concurrent | Allow normal token renewal |
| **Logout** | 10 requests | 1 minute | 2 concurrent | Normal logout operations |
| **Change Password** | 5 requests | 5 minutes | 1 concurrent | Security-sensitive operation |
| **Monitoring APIs** | 200 requests | 1 minute | 10 concurrent | Dashboard operations |
| **All Other APIs** | 500 requests | 1 minute | 20 concurrent | Normal business operations |

### **Rate Limiting Levels**

```mermaid
graph TD
    A[Request Received] --> B{Check Rate Limit}
    B -->|Within Limits| C[Process Request]
    B -->|Limit Exceeded| D[Return HTTP 429]
    
    C --> E{Check Concurrent Limit}
    E -->|Available Slot| F[Execute API Logic]
    E -->|No Slots Available| G[Wait or Return 429]
    
    F --> H[Return Response]
    D --> I[Add Retry-After Header]
    G --> I
    
    style D fill:#ffebee
    style G fill:#fff3e0
    style F fill:#e8f5e8
```

---

## 🔍 **How Rate Limiting Works**

### **User Identification**

The system identifies users in this priority order:

1. **Authenticated Users** - `UserId` from JWT token (most specific)
2. **User Code** - Business user code from context
3. **Third-Party Apps** - `pair-code` from headers
4. **Anonymous Users** - IP address (fallback)

```csharp
// Rate limiting key examples
"user:12345"           // Authenticated internal user
"usercode:john.doe"    // User business code
"product:MOBILE_APP"   // Third-party application
"ip:192.168.1.100"     // Anonymous/fallback
```

### **Rate Limit Tracking**

```mermaid
sequenceDiagram
    participant Client
    participant RateLimit as Rate Limiting
    participant Cache as Memory Cache
    participant API as API Logic
    
    Client->>RateLimit: API Request
    RateLimit->>Cache: Check Counter (user:123:/api/auth/login)
    Cache-->>RateLimit: Current Count: 3/10
    RateLimit->>Cache: Increment Counter
    Cache-->>RateLimit: New Count: 4/10
    RateLimit->>API: Allow Request
    API-->>Client: Response + Headers
    
    Note over Client: X-RateLimit-Limit: 10<br/>X-RateLimit-Remaining: 6<br/>X-RateLimit-Reset: 60
```

---

## 📈 **Response Headers**

### **Rate Limit Information Headers**

Every response includes rate limiting information:

```http
HTTP/1.1 200 OK
X-RateLimit-Limit: 10
X-RateLimit-Remaining: 6
X-RateLimit-Reset: 45
Content-Type: application/json

{
  "Success": true,
  "Data": { ... }
}
```

### **Rate Limited Response (HTTP 429)**

When rate limit is exceeded:

```http
HTTP/1.1 429 Too Many Requests
Retry-After: 60
X-RateLimit-Limit: 10
X-RateLimit-Remaining: 0
Content-Type: application/json

{
  "Success": false,
  "Message": "Rate limit exceeded. Please try again later.",
  "Data": null,
  "Errors": [],
  "StatusCode": 429
}
```

---

## 💡 **Best Practices for Developers**

### **✅ DO: Implement Proper Error Handling**

```javascript
// JavaScript example
async function callAPI(endpoint, data) {
    try {
        const response = await fetch(endpoint, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${token}`
            },
            body: JSON.stringify(data)
        });
        
        if (response.status === 429) {
            // Rate limited - get retry delay
            const retryAfter = response.headers.get('Retry-After');
            console.log(`Rate limited. Retry after ${retryAfter} seconds`);
            
            // Wait and retry
            await new Promise(resolve => setTimeout(resolve, retryAfter * 1000));
            return callAPI(endpoint, data); // Retry
        }
        
        return await response.json();
    } catch (error) {
        console.error('API call failed:', error);
        throw error;
    }
}
```

### **✅ DO: Respect Rate Limit Headers**

```csharp
// C# example
public async Task<ApiResponse> CallAPIAsync(string endpoint, object data)
{
    var response = await httpClient.PostAsync(endpoint, JsonContent.Create(data));
    
    // Check rate limit headers
    if (response.Headers.TryGetValues("X-RateLimit-Remaining", out var remaining))
    {
        var remainingCount = int.Parse(remaining.First());
        if (remainingCount < 3)
        {
            // Approaching rate limit - slow down requests
            await Task.Delay(1000);
        }
    }
    
    if (response.StatusCode == HttpStatusCode.TooManyRequests)
    {
        if (response.Headers.TryGetValues("Retry-After", out var retryAfter))
        {
            var delay = int.Parse(retryAfter.First()) * 1000;
            await Task.Delay(delay);
            return await CallAPIAsync(endpoint, data); // Retry
        }
    }
    
    return await response.Content.ReadFromJsonAsync<ApiResponse>();
}
```

### **✅ DO: Implement Exponential Backoff**

```python
# Python example
import time
import random

async def call_api_with_backoff(endpoint, data, max_retries=3):
    for attempt in range(max_retries):
        try:
            response = await http_client.post(endpoint, json=data)
            
            if response.status_code == 429:
                retry_after = int(response.headers.get('Retry-After', 60))
                # Exponential backoff with jitter
                delay = min(retry_after * (2 ** attempt) + random.uniform(0, 1), 300)
                print(f"Rate limited. Waiting {delay} seconds before retry {attempt + 1}")
                await asyncio.sleep(delay)
                continue
            
            return response.json()
            
        except Exception as e:
            if attempt == max_retries - 1:
                raise e
            await asyncio.sleep(2 ** attempt)
```

### **❌ DON'T: Ignore Rate Limits**

```javascript
// ❌ BAD: Ignoring rate limits
async function badExample() {
    // DON'T do this - will get blocked
    for (let i = 0; i < 100; i++) {
        await callAPI('/api/auth/login', credentials); // Will hit rate limit
    }
}

// ❌ BAD: No error handling
fetch('/api/data')
    .then(response => response.json()) // Will fail on 429
    .then(data => console.log(data));
```

---

## 🛠️ **Client Implementation Examples**

### **React/JavaScript Client**

```javascript
class APIClient {
    constructor(baseURL, token) {
        this.baseURL = baseURL;
        this.token = token;
        this.rateLimitInfo = {};
    }
    
    async request(endpoint, options = {}) {
        const url = `${this.baseURL}${endpoint}`;
        
        // Check if we're approaching rate limit
        const limitInfo = this.rateLimitInfo[endpoint];
        if (limitInfo && limitInfo.remaining < 3) {
            console.warn(`Approaching rate limit for ${endpoint}. Remaining: ${limitInfo.remaining}`);
        }
        
        const response = await fetch(url, {
            ...options,
            headers: {
                'Authorization': `Bearer ${this.token}`,
                'Content-Type': 'application/json',
                ...options.headers
            }
        });
        
        // Update rate limit info
        this.updateRateLimitInfo(endpoint, response.headers);
        
        if (response.status === 429) {
            const retryAfter = parseInt(response.headers.get('Retry-After') || '60');
            throw new RateLimitError(`Rate limit exceeded. Retry after ${retryAfter} seconds`, retryAfter);
        }
        
        return response;
    }
    
    updateRateLimitInfo(endpoint, headers) {
        this.rateLimitInfo[endpoint] = {
            limit: parseInt(headers.get('X-RateLimit-Limit') || '0'),
            remaining: parseInt(headers.get('X-RateLimit-Remaining') || '0'),
            reset: parseInt(headers.get('X-RateLimit-Reset') || '0')
        };
    }
}

class RateLimitError extends Error {
    constructor(message, retryAfter) {
        super(message);
        this.retryAfter = retryAfter;
    }
}
```

### **C# Client with Polly**

```csharp
public class BrandIntelleAPIClient
{
    private readonly HttpClient _httpClient;
    private readonly IAsyncPolicy<HttpResponseMessage> _retryPolicy;
    
    public BrandIntelleAPIClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
        
        // Configure retry policy for rate limiting
        _retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => r.StatusCode == HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: (retryAttempt, result, context) =>
                {
                    var retryAfter = result?.Result?.Headers?.RetryAfter?.Delta ?? TimeSpan.FromSeconds(60);
                    return retryAfter;
                },
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    Console.WriteLine($"Rate limited. Retry {retryCount} after {timespan.TotalSeconds} seconds");
                }
            );
    }
    
    public async Task<T> PostAsync<T>(string endpoint, object data)
    {
        var response = await _retryPolicy.ExecuteAsync(async () =>
        {
            var json = JsonSerializer.Serialize(data);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            return await _httpClient.PostAsync(endpoint, content);
        });
        
        response.EnsureSuccessStatusCode();
        var responseJson = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<T>(responseJson);
    }
}
```

---

## 📊 **Monitoring Rate Limits**

### **Dashboard Metrics**

The monitoring dashboard shows rate limiting metrics:

- **Rate Limit Hit Rate** - Percentage of requests that hit rate limits
- **Top Rate Limited Endpoints** - Which APIs are being limited most
- **Rate Limited Users** - Which users are hitting limits frequently
- **Rate Limit Trends** - Historical rate limiting patterns

### **Alerts and Notifications**

```json
// Example monitoring alert configuration
{
  "rateLimitAlerts": {
    "highHitRate": {
      "threshold": "10%",
      "window": "5 minutes",
      "action": "notify_admin"
    },
    "userBlocked": {
      "threshold": "5 consecutive 429s",
      "action": "investigate_user"
    },
    "endpointOverloaded": {
      "threshold": "50% rate limit hit rate",
      "window": "1 minute",
      "action": "scale_resources"
    }
  }
}
```

---

## 🔧 **Configuration and Tuning**

### **Adjusting Rate Limits**

Rate limits can be adjusted in the `RateLimitingMiddleware`:

```csharp
// Current configuration
private readonly Dictionary<string, RateLimitConfig> _rateLimits = new()
{
    // Increase limits for high-traffic endpoints
    { "/api/monitoring", new RateLimitConfig { MaxRequests = 500, WindowMinutes = 1, MaxConcurrent = 20 } },
    
    // Decrease limits for security-sensitive endpoints
    { "/api/auth/changepassword", new RateLimitConfig { MaxRequests = 3, WindowMinutes = 10, MaxConcurrent = 1 } },
    
    // Custom limits for specific business needs
    { "/api/reports/generate", new RateLimitConfig { MaxRequests = 5, WindowMinutes = 5, MaxConcurrent = 2 } }
};
```

### **Environment-Specific Limits**

```json
// appsettings.Development.json
{
  "RateLimiting": {
    "LoginAPI": {
      "MaxRequests": 50,
      "WindowMinutes": 1
    }
  }
}

// appsettings.Production.json
{
  "RateLimiting": {
    "LoginAPI": {
      "MaxRequests": 10,
      "WindowMinutes": 1
    }
  }
}
```

---

## 🎯 **Testing Rate Limits**

### **Manual Testing**

```bash
# Test login rate limiting
for i in {1..15}; do
  curl -X POST "https://localhost:7000/api/auth/login" \
    -H "Content-Type: application/json" \
    -d '{"username":"test","password":"test"}' \
    -w "Status: %{http_code}, Time: %{time_total}s\n"
done

# Expected: First 10 succeed, then 429 responses
```

### **Automated Testing**

```csharp
[Test]
public async Task RateLimit_ShouldBlock_ExcessiveRequests()
{
    // Arrange
    var client = _factory.CreateClient();
    var loginRequest = new { username = "test", password = "test" };
    
    // Act - Make 15 requests rapidly
    var tasks = Enumerable.Range(1, 15)
        .Select(_ => client.PostAsJsonAsync("/api/auth/login", loginRequest))
        .ToArray();
    
    var responses = await Task.WhenAll(tasks);
    
    // Assert
    var successCount = responses.Count(r => r.IsSuccessStatusCode);
    var rateLimitedCount = responses.Count(r => r.StatusCode == HttpStatusCode.TooManyRequests);
    
    Assert.That(successCount, Is.LessThanOrEqualTo(10));
    Assert.That(rateLimitedCount, Is.GreaterThan(0));
}
```

---

## 🚨 **Troubleshooting Rate Limits**

### **Common Issues**

#### **Issue 1: Legitimate Users Getting Blocked**
```bash
# Check rate limit configuration
# Increase limits if needed for normal business operations

# Check user identification
# Ensure users are properly identified (not all using same IP)
```

#### **Issue 2: Rate Limits Not Working**
```bash
# Check middleware order
# AuthorizationMiddleware must be before RateLimitingMiddleware

# Check memory cache
# Ensure IMemoryCache is registered in DI container
```

#### **Issue 3: Inconsistent Rate Limiting**
```bash
# Check load balancer configuration
# Ensure sticky sessions or shared cache for rate limiting

# Check time synchronization
# Ensure all servers have synchronized clocks
```

---

## 📈 **Performance Impact**

### **Overhead Analysis**

Rate limiting adds minimal overhead:

- **Memory Usage**: ~1KB per active user per endpoint
- **CPU Impact**: <1ms per request for rate limit check
- **Network Impact**: 3 additional response headers (~50 bytes)

### **Benefits vs. Costs**

| Aspect | Cost | Benefit |
|--------|------|---------|
| **Memory** | 1KB per user | Prevents system overload |
| **CPU** | <1ms per request | Eliminates 100% CPU spikes |
| **Complexity** | Additional middleware | Prevents application crashes |
| **Maintenance** | Rate limit monitoring | Improved user experience |

---

## 🎯 **Best Practices Summary**

### **For API Consumers**

1. ✅ **Always handle HTTP 429 responses**
2. ✅ **Respect Retry-After headers**
3. ✅ **Implement exponential backoff**
4. ✅ **Monitor rate limit headers**
5. ✅ **Cache responses when possible**
6. ✅ **Use connection pooling**
7. ✅ **Batch requests when appropriate**

### **For API Developers**

1. ✅ **Set generous limits for normal usage**
2. ✅ **Monitor rate limit hit rates**
3. ✅ **Provide clear error messages**
4. ✅ **Include helpful response headers**
5. ✅ **Document rate limits clearly**
6. ✅ **Test rate limiting thoroughly**
7. ✅ **Adjust limits based on usage patterns**

---

**⚡ Rate limiting ensures your BrandIntelle API remains fast, stable, and available for all users!**
