using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Brandintelle.Shared.Response;

namespace Brandintelle.API.Middleware;

public class RequestDeduplicationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IMemoryCache _cache;
    private readonly ILogger<RequestDeduplicationMiddleware> _logger;

    // Endpoints that need deduplication protection
    private readonly HashSet<string> _protectedEndpoints = new(StringComparer.OrdinalIgnoreCase)
    {
        "/api/auth/login",
        "/api/auth/logout",
        "/api/auth/refresh",
        "/api/auth/changepassword"
    };

    public RequestDeduplicationMiddleware(RequestDelegate next, IMemoryCache cache, ILogger<RequestDeduplicationMiddleware> logger)
    {
        _next = next;
        _cache = cache;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "";

        // Only apply deduplication to protected endpoints
        if (!IsProtectedEndpoint(path))
        {
            await _next(context);
            return;
        }

        // Generate request fingerprint
        var requestFingerprint = await GenerateRequestFingerprint(context);
        var cacheKey = $"dedup:{requestFingerprint}";

        // Check if this exact request is already being processed
        if (_cache.TryGetValue(cacheKey, out var existingResponse))
        {
            _logger.LogWarning("Duplicate request detected and blocked: {Path} from {ClientId}", path, GetClientId(context));

            if (existingResponse is string cachedResult)
            {
                // Return cached response
                context.Response.StatusCode = 200;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(cachedResult);
                return;
            }
            else
            {
                // Request is still processing, return conflict
                await WriteDuplicateRequestResponse(context);
                return;
            }
        }

        // Mark request as being processed
        _cache.Set(cacheKey, "processing", TimeSpan.FromSeconds(30));

        try
        {
            // Capture response for caching
            var originalBodyStream = context.Response.Body;
            using var responseBodyStream = new MemoryStream();
            context.Response.Body = responseBodyStream;

            await _next(context);

            // Cache successful responses for a short time
            if (context.Response.StatusCode == 200)
            {
                responseBodyStream.Seek(0, SeekOrigin.Begin);
                var responseBody = await new StreamReader(responseBodyStream).ReadToEndAsync();

                // Cache the response for 5 seconds to handle rapid duplicate requests
                _cache.Set(cacheKey, responseBody, TimeSpan.FromSeconds(5));

                // Write response back to original stream
                responseBodyStream.Seek(0, SeekOrigin.Begin);
                await responseBodyStream.CopyToAsync(originalBodyStream);
            }
            else
            {
                // Don't cache error responses, just remove processing marker
                _cache.Remove(cacheKey);

                // Write response back to original stream
                responseBodyStream.Seek(0, SeekOrigin.Begin);
                await responseBodyStream.CopyToAsync(originalBodyStream);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing request: {Path}", path);
            _cache.Remove(cacheKey);
            throw;
        }
    }

    private bool IsProtectedEndpoint(string path)
    {
        return _protectedEndpoints.Any(endpoint => path.StartsWith(endpoint, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<string> GenerateRequestFingerprint(HttpContext context)
    {
        var clientId = GetClientId(context);
        var path = context.Request.Path.Value ?? "";
        var method = context.Request.Method;

        // Include request body for POST requests
        string bodyContent = "";
        if (context.Request.Method == "POST" && context.Request.ContentLength > 0)
        {
            context.Request.EnableBuffering();
            var buffer = new byte[context.Request.ContentLength.Value];
            await context.Request.Body.ReadAsync(buffer, 0, buffer.Length);
            bodyContent = Encoding.UTF8.GetString(buffer);
            context.Request.Body.Position = 0; // Reset for next middleware
        }

        var fingerprint = $"{clientId}:{method}:{path}:{bodyContent}";

        // Generate hash for consistent key length
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(fingerprint));
        return Convert.ToBase64String(hashBytes);
    }

    private string GetClientId(HttpContext context)
    {
        // Try to get user identifier from context.Items (set by AuthorizationMiddleware)
        var userId = context.Items?["UserId"]?.ToString();
        if (!string.IsNullOrEmpty(userId))
            return userId;

        var userCode = context.Items?["UserCode"]?.ToString();
        if (!string.IsNullOrEmpty(userCode))
            return userCode;

        // For third-party calls (from headers)
        var productCode = context.Request.Headers["pair-code"].FirstOrDefault();
        if (!string.IsNullOrEmpty(productCode))
            return productCode;

        // For anonymous calls or when context.Items not set yet, fall back to IP
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private async Task WriteDuplicateRequestResponse(HttpContext context)
    {
        var response = CommonResponse<object>.ErrorResult("Duplicate request detected. Please wait for the previous request to complete.", 409);

        context.Response.StatusCode = 409; // Conflict
        context.Response.ContentType = "application/json";

        var jsonResponse = JsonSerializer.Serialize(response);
        await context.Response.WriteAsync(jsonResponse);
    }
}
