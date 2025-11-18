using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;
using System.Net;
using Brandintelle.Shared.Response;
using System.Text.Json;

namespace Brandintelle.API.Middleware;

public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IMemoryCache _cache;
    private readonly ILogger<RateLimitingMiddleware> _logger;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _semaphores = new();

    // Rate limiting configuration - Generous for genuine users, strict for abuse
    private readonly Dictionary<string, RateLimitConfig> _rateLimits = new()
    {
        // Login API - Allow reasonable retry attempts but prevent rapid-fire abuse
        { "/api/auth/login", new RateLimitConfig { MaxRequests = 10, WindowMinutes = 1, MaxConcurrent = 2 } },
        
        // Other auth APIs - More generous for normal usage
        { "/api/auth/refresh", new RateLimitConfig { MaxRequests = 30, WindowMinutes = 1, MaxConcurrent = 3 } },
        { "/api/auth/logout", new RateLimitConfig { MaxRequests = 10, WindowMinutes = 1, MaxConcurrent = 2 } },
        { "/api/auth/changepassword", new RateLimitConfig { MaxRequests = 5, WindowMinutes = 5, MaxConcurrent = 1 } },
        
        // Monitoring APIs - Higher limits for dashboards
        { "/api/monitoring", new RateLimitConfig { MaxRequests = 200, WindowMinutes = 1, MaxConcurrent = 10 } },
        
        // General API limits - Very generous for normal business operations
        { "default", new RateLimitConfig { MaxRequests = 500, WindowMinutes = 1, MaxConcurrent = 20 } }
    };

    public RateLimitingMiddleware(RequestDelegate next, IMemoryCache cache, ILogger<RateLimitingMiddleware> logger)
    {
        _next = next;
        _cache = cache;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip rate limiting for health checks and monitoring
        var path = context.Request.Path.Value?.ToLower() ?? "";
        if (path.Contains("/health") || path.Contains("/swagger") || path.Contains("/monitoring/dashboard"))
        {
            await _next(context);
            return;
        }

        var clientId = GetClientIdentifier(context);
        var endpoint = GetEndpointKey(path);
        var config = GetRateLimitConfig(endpoint);

        // Check rate limits
        if (!await CheckRateLimit(clientId, endpoint, config))
        {
            await WriteRateLimitResponse(context, "Rate limit exceeded. Please try again later.");
            return;
        }

        // Check concurrent request limits
        var semaphoreKey = $"{clientId}:{endpoint}";
        var semaphore = _semaphores.GetOrAdd(semaphoreKey, _ => new SemaphoreSlim(config.MaxConcurrent, config.MaxConcurrent));

        if (!await semaphore.WaitAsync(TimeSpan.FromSeconds(1)))
        {
            await WriteRateLimitResponse(context, "Too many concurrent requests. Please try again later.");
            return;
        }

        try
        {
            await _next(context);
        }
        finally
        {
            semaphore.Release();
        }
    }

    private string GetClientIdentifier(HttpContext context)
    {
        // Try to get user identifier from context.Items (set by AuthorizationMiddleware)
        var userId = context.Items?["UserId"]?.ToString();
        if (!string.IsNullOrEmpty(userId))
            return $"user:{userId}";

        var userCode = context.Items?["UserCode"]?.ToString();
        if (!string.IsNullOrEmpty(userCode))
            return $"usercode:{userCode}";

        // For third-party calls (from headers)
        var productCode = context.Request.Headers["pair-code"].FirstOrDefault();
        if (!string.IsNullOrEmpty(productCode))
            return $"product:{productCode}";

        // For anonymous calls or when context.Items not set yet, use IP-based identification
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
            return $"ip:{forwardedFor.Split(',')[0].Trim()}";

        return $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";
    }

    private string GetEndpointKey(string path)
    {
        // Check for specific endpoint matches
        foreach (var endpoint in _rateLimits.Keys)
        {
            if (endpoint != "default" && path.StartsWith(endpoint))
                return endpoint;
        }
        return "default";
    }

    private RateLimitConfig GetRateLimitConfig(string endpoint)
    {
        return _rateLimits.TryGetValue(endpoint, out var config) ? config : _rateLimits["default"];
    }

    private async Task<bool> CheckRateLimit(string clientId, string endpoint, RateLimitConfig config)
    {
        var cacheKey = $"ratelimit:{clientId}:{endpoint}";
        var requestCount = _cache.Get<int?>(cacheKey) ?? 0;

        if (requestCount >= config.MaxRequests)
        {
            _logger.LogWarning("Rate limit exceeded for client {ClientId} on endpoint {Endpoint}. Count: {Count}/{Max}",
                clientId, endpoint, requestCount, config.MaxRequests);
            return false;
        }

        // Increment counter
        _cache.Set(cacheKey, requestCount + 1, TimeSpan.FromMinutes(config.WindowMinutes));
        return true;
    }

    private async Task WriteRateLimitResponse(HttpContext context, string message)
    {
        var response = CommonResponse<object>.ErrorResult(message, 429);

        context.Response.StatusCode = 429; // Too Many Requests
        context.Response.ContentType = "application/json";

        // Add rate limit headers
        context.Response.Headers["Retry-After"] = "60";
        context.Response.Headers["X-RateLimit-Limit"] = "10";
        context.Response.Headers["X-RateLimit-Remaining"] = "0";

        var jsonResponse = JsonSerializer.Serialize(response);
        await context.Response.WriteAsync(jsonResponse);
    }
}

public class RateLimitConfig
{
    public int MaxRequests { get; set; }
    public int WindowMinutes { get; set; }
    public int MaxConcurrent { get; set; }
}
