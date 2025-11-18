using Microsoft.AspNetCore.Authorization;
using Brandintelle.Application.Interfaces.Services;
using Brandintelle.Application.DTOs.Monitoring;
using Brandintelle.Application.DTOs.Cache;
using Brandintelle.Application.Interfaces.Repositories;
using Brandintelle.Persistence.Entities;
using Brandintelle.Shared.Response;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Brandintelle.API.Middleware;

public class AuthorizationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuthorizationMiddleware> _logger;

    public AuthorizationMiddleware(
        RequestDelegate next,
    ILogger<AuthorizationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestPath = context.Request.Path.Value ?? "";
        var requestMethod = context.Request.Method;
        string? userCode = null;
        string? userId = null;
        Exception? authException = null;
        string? requestBody = null;
        string? responseBody = null;

        try
        {
            // Skip monitoring for health checks and swagger
            if (ShouldSkipMonitoring(requestPath))
            {
                await _next(context);
                return;
            }

            // Capture request body for POST/PUT requests
            if (context.Request.Method == "POST" || context.Request.Method == "PUT")
            {
                requestBody = await CaptureRequestBody(context);
            }

            // Resolve scoped services from the request scope
            var jwtTokenService = context.RequestServices.GetRequiredService<IJwtTokenService>();

            // Check if endpoint allows anonymous access
            var endpoint = context.GetEndpoint();
            bool allowAnonymous = endpoint?.Metadata?.GetMetadata<AllowAnonymousAttribute>() != null;

            if (!allowAnonymous)
            {
                // Check source-type header (INTERNAL = 1, THIRDPARTY = 2)
                var sourceTypeHeader = context.Request.Headers["source-type"].FirstOrDefault();
                int sourceType = 1; // Default to INTERNAL (matches old project)

                if (!string.IsNullOrEmpty(sourceTypeHeader) && int.TryParse(sourceTypeHeader, out var parsedSourceType))
                {
                    sourceType = parsedSourceType;
                }

                if (sourceType == 1) // INTERNAL - JWT Token validation
                {
                    var (code, id) = await HandleInternalAuthentication(context, jwtTokenService);
                    userCode = code;
                    userId = id;
                }
                else if (sourceType == 2) // THIRDPARTY - Secret key validation
                {
                    await HandleThirdPartyAuthentication(context);
                }
                else
                {
                    await WriteUnauthorizedResponse(context, "Invalid source type");
                    return;
                }
            }

            // Capture response body
            var originalBodyStream = context.Response.Body;
            using var responseBodyStream = new MemoryStream();
            context.Response.Body = responseBodyStream;

            // Continue with the request
            await _next(context);

            // Capture response body after request processing
            responseBody = await CaptureResponseBody(context, originalBodyStream, responseBodyStream);
        }
        catch (Exception ex)
        {
            authException = ex;
            _logger.LogError(ex, "Error in authorization middleware");
            await WriteUnauthorizedResponse(context, "Authorization failed");
        }
        finally
        {
            stopwatch.Stop();

            // Log API call for monitoring (resolve service in finally block)
            await LogApiCall(context, requestMethod, requestPath, stopwatch.ElapsedMilliseconds, userCode, userId, authException, requestBody, responseBody);
        }
    }

    private async Task WriteUnauthorizedResponse(HttpContext context, string message)
    {
        var response = CommonResponse<object>.ErrorResult(message, 401);

        context.Response.StatusCode = 401;
        context.Response.ContentType = "application/json";

        var jsonResponse = JsonSerializer.Serialize(response);
        await context.Response.WriteAsync(jsonResponse);
    }

    private async Task LogApiCall(HttpContext context, string method, string endpoint, long responseTimeMs, string? userCode, string? userId, Exception? exception, string? requestBody = null, string? responseBody = null)
    {
        try
        {
            // Resolve monitoring service from request scope
            var monitoringService = context.RequestServices.GetRequiredService<IApiMonitoringService>();

            var logDto = new ApiCallLogDto
            {
                Endpoint = $"{method} {endpoint}",
                Method = method,
                StatusCode = context.Response.StatusCode,
                ResponseTimeMs = responseTimeMs,
                UserId = userId,
                IpAddress = GetClientIpAddress(context),
                UserAgent = context.Request.Headers.UserAgent.ToString(),
                RequestBody = requestBody,
                ResponseBody = responseBody,
                ErrorMessage = exception?.Message,
                Timestamp = DateTime.Now
            };

            await monitoringService.LogApiCallAsync(logDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to log API call to monitoring service");
        }
    }

    private bool ShouldSkipMonitoring(string path)
    {
        var pathValue = path.ToLower();

        return pathValue == "/" ||                          // Skip root path
               pathValue.StartsWith("/health") ||
               pathValue.StartsWith("/swagger") ||
               pathValue.StartsWith("/api/health") ||
               pathValue.Contains("favicon.ico") ||
               pathValue.Contains(".css") ||
               pathValue.Contains(".js") ||
               pathValue.Contains(".ico");
    }

    private string GetClientIpAddress(HttpContext context)
    {
        // Check for forwarded IP first (in case of proxy/load balancer)
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            return forwardedFor.Split(',')[0].Trim();
        }

        var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(realIp))
        {
            return realIp;
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
    }

    private async Task<(string? userCode, string? userId)> HandleInternalAuthentication(HttpContext context, IJwtTokenService jwtTokenService)
    {
        string? userCode = null;
        string? userId = null;

        // Get authorization header
        if (!context.Request.Headers.ContainsKey("Authorization"))
        {
            await WriteUnauthorizedResponse(context, "Authorization header is missing");
            return (null, null);
        }

        var authHeader = context.Request.Headers["Authorization"].ToString();
        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
        {
            await WriteUnauthorizedResponse(context, "Invalid authorization header format");
            return (null, null);
        }

        var token = authHeader.Substring("Bearer ".Length).Trim();

        if (!await jwtTokenService.ValidateTokenAsync(token))
        {
            await WriteUnauthorizedResponse(context, "Invalid or expired token");
            return (null, null);
        }

        // Decode token and add user information to context
        var tokenDetails = jwtTokenService.Decode(token);

        if (tokenDetails.ContainsKey("UserCode"))
        {
            userCode = tokenDetails["UserCode"]?.ToString();
            context.Items["UserCode"] = userCode;
        }

        if (tokenDetails.ContainsKey("sub"))
        {
            userId = tokenDetails["sub"]?.ToString();
            context.Items["UserId"] = userId;
        }

        if (tokenDetails.ContainsKey("AppCode"))
        {
            context.Items["AppCode"] = tokenDetails["AppCode"]?.ToString();
        }

        if (tokenDetails.ContainsKey("AccessTakenBy"))
        {
            context.Items["AccessTakenBy"] = tokenDetails["AccessTakenBy"]?.ToString();
        }

        // Add the additional profile claims from JWT token (like old system)
        if (tokenDetails.ContainsKey("AgencyGroupID"))
        {
            context.Items["AgencyGroupID"] = tokenDetails["AgencyGroupID"]?.ToString();
        }

        if (tokenDetails.ContainsKey("ProfileName"))
        {
            context.Items["ProfileName"] = tokenDetails["ProfileName"]?.ToString();
        }

        if (tokenDetails.ContainsKey("AllowConfidential"))
        {
            context.Items["AllowConfidential"] = tokenDetails["AllowConfidential"]?.ToString();
        }

        if (tokenDetails.ContainsKey("AllowVendorConfidentialUpload"))
        {
            context.Items["AllowVendorConfidentialUpload"] = tokenDetails["AllowVendorConfidentialUpload"]?.ToString();
        }

        // Handle BI source type with department and brand rights (Redis implementation)
        if (tokenDetails.ContainsKey("SourceType") &&
            tokenDetails["SourceType"]?.ToString()?.ToUpper() == "BI")
        {
            context.Items["SourceType"] = "BI";

            // Get cached user rights from Redis (replacing MemCache)
            var cacheService = context.RequestServices.GetRequiredService<ICacheService>();
            var appCode = tokenDetails.GetValueOrDefault("AppCode")?.ToString() ?? "";

            // Try to get from Redis cache first (using UserCode as key)
            var userRights = await cacheService.GetUserRightsAsync(userCode!, appCode);

            if (userRights != null && userRights.CachedAt.Add(userRights.ExpiresIn) > DateTime.Now)
            {
                // Use cached rights
                context.Items["DepartmentsRights"] = userRights.DepartmentRights;
                context.Items["BrandRights"] = userRights.BrandRights;
                context.Items["ActivityRights"] = userRights.ActivityRights;
            }
            else
            {
                // Cache miss or expired - get from database and cache
                var departmentRights = await GetUserDepartmentRights(context, userId!);
                var brandRights = await GetUserBrandRights(context, userId!);
                var activityRights = await GetUserActivityRights(context, userId!);

                // Cache the rights in Redis using UserCode as key
                var newUserRights = new UserRightsCache
                {
                    UserId = userId!,
                    AppCode = appCode,
                    UserCode = userCode ?? "",
                    DepartmentRights = departmentRights,
                    BrandRights = brandRights,
                    ActivityRights = activityRights,
                    CachedAt = DateTime.Now,
                    ExpiresIn = TimeSpan.FromHours(1)
                };

                await cacheService.SetUserRightsAsync(userCode!, appCode, newUserRights);

                context.Items["DepartmentsRights"] = departmentRights;
                context.Items["BrandRights"] = brandRights;
                context.Items["ActivityRights"] = activityRights;
            }
        }

        return (userCode, userId);
    }

    private async Task HandleThirdPartyAuthentication(HttpContext context)
    {
        var errors = new Dictionary<string, object>();

        // Get required headers for third-party authentication
        var productCode = context.Request.Headers["pair-code"].FirstOrDefault();
        var productName = context.Request.Headers["product-name"].FirstOrDefault();
        var secretKey = context.Request.Headers["secret-key"].FirstOrDefault();

        // Validate required headers
        if (string.IsNullOrEmpty(productCode))
        {
            errors.Add("InvalidProductCode", "ProductCode cannot be null or empty");
        }

        if (string.IsNullOrEmpty(secretKey))
        {
            errors.Add("InvalidSecretKey", "SecretKey cannot be null or empty");
        }

        if (errors.Count > 0)
        {
            var response = CommonResponse<object>.ErrorResult("Invalid Request Headers", 403);
            response.Data = errors;

            context.Response.StatusCode = 403;
            context.Response.ContentType = "application/json";

            var jsonResponse = JsonSerializer.Serialize(response);
            await context.Response.WriteAsync(jsonResponse);
            return;
        }

        // Validate product code and secret key against database
        var isValid = await ValidateThirdPartyCredentials(context, productCode!, secretKey!);

        if (!isValid)
        {
            _logger.LogError("Invalid Product Code and Secret Key: {ProductCode}", productCode);

            var response = CommonResponse<object>.ErrorResult("Invalid Product Code and Secret Key", 403);

            context.Response.StatusCode = 403;
            context.Response.ContentType = "application/json";

            var jsonResponse = JsonSerializer.Serialize(response);
            await context.Response.WriteAsync(jsonResponse);
            return;
        }

        // Set third-party context items
        context.Items["ProductCode"] = productCode;
        context.Items["SecretKey"] = secretKey;
        context.Items["SourceType"] = "THIRDPARTY";

        // Check if third-party call includes user information for rights management
        await HandleThirdPartyUserRights(context);
    }

    private async Task<bool> ValidateThirdPartyCredentials(HttpContext context, string productCode, string secretKey)
    {
        try
        {
            // Resolve repository from request scope
            var productMappingRepository = context.RequestServices.GetRequiredService<IGenericRepository<Admin_ProductMasterMapping>>();

            if (!int.TryParse(productCode, out var pairCode))
            {
                return false;
            }

            var products = await productMappingRepository.FindAsync(p =>
                p.PairCode == pairCode &&
                p.Product1Key == secretKey &&
                p.IsActive == true);

            return products.Any();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating third-party credentials");
            return false;
        }
    }

    private async Task<List<int>> GetUserDepartmentRights(HttpContext context, string userId)
    {
        try
        {
            // Get user's profile first, then get department rights based on profile
            var userRepository = context.RequestServices.GetRequiredService<IGenericRepository<Sec_UserMaster>>();
            var user = await userRepository.FindAsync(u => u.UserID == int.Parse(userId));
            var userProfile = user.FirstOrDefault();

            if (userProfile?.ProfileID == null)
            {
                return new List<int>();
            }

            // Get department rights based on user's profile
            var deptRightsRepository = context.RequestServices.GetRequiredService<IGenericRepository<DepartmentAccessRights>>();
            var deptRights = await deptRightsRepository.FindAsync(d => d.Fk_Admin_ProfileTemplate == userProfile.ProfileID.Value);

            return deptRights.Where(dr => dr.DepartmentID.HasValue).Select(dr => dr.DepartmentID.Value).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting department rights for user: {UserId}", userId);
            return new List<int>();
        }
    }

    private async Task<List<int>> GetUserBrandRights(HttpContext context, string userId)
    {
        try
        {
            // Get user's profile first, then get brand rights based on profile
            var userRepository = context.RequestServices.GetRequiredService<IGenericRepository<Sec_UserMaster>>();
            var user = await userRepository.FindAsync(u => u.UserID == int.Parse(userId));
            var userProfile = user.FirstOrDefault();

            if (userProfile?.ProfileID == null)
            {
                return new List<int>();
            }

            // Get brand rights based on user's profile
            var brandRightsRepository = context.RequestServices.GetRequiredService<IGenericRepository<BrandAccessRights>>();
            var brandRights = await brandRightsRepository.FindAsync(b => b.Fk_Admin_ProfileTemplate == userProfile.ProfileID.Value);

            return brandRights.Select(br => br.Fk_Sec_BrandMaster).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting brand rights for user: {UserId}", userId);
            return new List<int>();
        }
    }

    private async Task<List<int>> GetUserActivityRights(HttpContext context, string userId)
    {
        try
        {
            // Get user's profile first, then get activity rights based on profile
            var userRepository = context.RequestServices.GetRequiredService<IGenericRepository<Sec_UserMaster>>();
            var user = await userRepository.FindAsync(u => u.UserID == int.Parse(userId));
            var userProfile = user.FirstOrDefault();

            if (userProfile?.ProfileID == null)
            {
                return new List<int>();
            }

            // Get activity rights based on user's profile
            var userAccessRightsRepository = context.RequestServices.GetRequiredService<IGenericRepository<UserAccessRights>>();
            var activityRights = await userAccessRightsRepository.FindAsync(u => u.Fk_Admin_ProfileTemplate == userProfile.ProfileID.Value);

            return activityRights.Where(ar => ar.Fk_Admin_ActivityMaster.HasValue)
                                .Select(ar => ar.Fk_Admin_ActivityMaster.Value)
                                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting activity rights for user: {UserId}", userId);
            return new List<int>();
        }
    }

    private async Task HandleThirdPartyUserRights(HttpContext context)
    {
        try
        {
            // For third-party calls, user information comes from request headers (if provided)
            // This is optional - third-party calls can work without user context
            var userCode = context.Request.Headers["user-code"].FirstOrDefault();
            var appCode = context.Request.Headers["app-code"].FirstOrDefault();
            var sourceTypeToken = context.Request.Headers["source-type-token"].FirstOrDefault(); // BI token for rights

            // Third-party calls don't use JWT tokens - they use their own authentication
            // User identification is optional and comes from headers when needed
            _logger.LogInformation("Third-party call - UserCode: {UserCode}, AppCode: {AppCode}, SourceTypeToken: {SourceTypeToken}",
                userCode, appCode, sourceTypeToken);

            // If no user information provided, skip rights management (this is normal for many third-party calls)
            if (string.IsNullOrEmpty(userCode))
            {
                _logger.LogInformation("Third-party call without user information - skipping rights management");
                return;
            }

            // Set user context items for third-party calls
            context.Items["UserCode"] = userCode;
            if (!string.IsNullOrEmpty(appCode))
                context.Items["AppCode"] = appCode;

            // If source type token indicates BI system, load user rights
            if (!string.IsNullOrEmpty(sourceTypeToken) && sourceTypeToken.ToUpper() == "BI")
            {
                context.Items["SourceTypeToken"] = sourceTypeToken;

                // Load user rights for third-party BI calls - this is REQUIRED for BI calls
                var rightsLoaded = await LoadThirdPartyUserRights(context, userCode, appCode);

                if (!rightsLoaded)
                {
                    _logger.LogWarning("Third-party BI call failed - no valid user rights found for user: {UserCode}", userCode);

                    var response = CommonResponse<object>.ErrorResult("Access denied: No valid user rights found for BI system access", 403);
                    context.Response.StatusCode = 403;
                    context.Response.ContentType = "application/json";

                    var jsonResponse = JsonSerializer.Serialize(response);
                    await context.Response.WriteAsync(jsonResponse);
                    return; // Stop processing - access denied
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling third-party user rights");

            // If this was a BI call that failed, we should deny access
            var sourceTypeToken = context.Request.Headers["source-type-token"].FirstOrDefault();
            if (!string.IsNullOrEmpty(sourceTypeToken) && sourceTypeToken.ToUpper() == "BI")
            {
                var response = CommonResponse<object>.ErrorResult("Access denied: Error validating BI system access", 403);
                context.Response.StatusCode = 403;
                context.Response.ContentType = "application/json";

                var jsonResponse = JsonSerializer.Serialize(response);
                await context.Response.WriteAsync(jsonResponse);
                return; // Stop processing
            }

            // For non-BI calls, continue without rights
        }
    }

    private async Task<bool> LoadThirdPartyUserRights(HttpContext context, string? userCode, string? appCode)
    {
        try
        {
            // Use userCode as the cache key for third-party calls
            if (string.IsNullOrEmpty(userCode) || string.IsNullOrEmpty(appCode))
            {
                _logger.LogWarning("Missing user code or app code for third-party rights loading");
                return false;
            }

            var cacheService = context.RequestServices.GetRequiredService<ICacheService>();

            // Try to get cached rights first
            var userRights = await cacheService.GetUserRightsAsync(userCode, appCode);

            if (userRights != null && userRights.CachedAt.Add(userRights.ExpiresIn) > DateTime.Now)
            {
                // Use cached rights - validate that user has at least some rights
                var hasRights = (userRights.DepartmentRights?.Count > 0) ||
                               (userRights.BrandRights?.Count > 0) ||
                               (userRights.ActivityRights?.Count > 0);

                if (!hasRights)
                {
                    _logger.LogWarning("Third-party BI call denied - user has no rights: {UserCode}", userCode);
                    return false;
                }

                context.Items["DepartmentsRights"] = userRights.DepartmentRights;
                context.Items["BrandRights"] = userRights.BrandRights;
                context.Items["ActivityRights"] = userRights.ActivityRights;

                _logger.LogInformation("Third-party call using cached rights for user: {UserCode}", userCode);
                return true;
            }
            else
            {
                // Cache miss or expired - get from database using userCode
                var userRepository = context.RequestServices.GetRequiredService<IGenericRepository<Sec_UserMaster>>();
                var users = await userRepository.FindAsync(u => u.UserCode == userCode);
                var user = users.FirstOrDefault();

                if (user == null)
                {
                    _logger.LogWarning("Third-party BI call denied - user not found: {UserCode}", userCode);
                    return false;
                }

                var actualUserId = user.UserID.ToString();

                var departmentRights = await GetUserDepartmentRights(context, actualUserId);
                var brandRights = await GetUserBrandRights(context, actualUserId);
                var activityRights = await GetUserActivityRights(context, actualUserId);

                // Validate that user has at least some rights for BI access
                var hasRights = (departmentRights?.Count > 0) ||
                               (brandRights?.Count > 0) ||
                               (activityRights?.Count > 0);

                if (!hasRights)
                {
                    _logger.LogWarning("Third-party BI call denied - user has no rights in database: {UserCode}", userCode);
                    return false;
                }

                // Cache the rights for future use
                var newUserRights = new UserRightsCache
                {
                    UserId = actualUserId,
                    AppCode = appCode,
                    UserCode = userCode,
                    DepartmentRights = departmentRights,
                    BrandRights = brandRights,
                    ActivityRights = activityRights,
                    CachedAt = DateTime.Now,
                    ExpiresIn = TimeSpan.FromHours(1)
                };

                await cacheService.SetUserRightsAsync(userCode, appCode, newUserRights);

                context.Items["DepartmentsRights"] = departmentRights;
                context.Items["BrandRights"] = brandRights;
                context.Items["ActivityRights"] = activityRights;

                _logger.LogInformation("Third-party call loaded and cached rights for user: {UserCode} - Departments: {DeptCount}, Brands: {BrandCount}, Activities: {ActivityCount}",
                    userCode, departmentRights.Count, brandRights.Count, activityRights.Count);

                return true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading third-party user rights for user: {UserCode}", userCode);
            return false; // Fail the request if rights loading fails for BI calls
        }
    }

    private async Task<string?> CaptureRequestBody(HttpContext context)
    {
        try
        {
            context.Request.EnableBuffering();
            context.Request.Body.Position = 0;

            using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;

            // Don't log sensitive data like passwords
            if (body.Contains("password", StringComparison.OrdinalIgnoreCase))
            {
                return "[SENSITIVE DATA HIDDEN]";
            }

            return string.IsNullOrEmpty(body) ? null : body;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to capture request body");
            return null;
        }
    }

    private async Task<string?> CaptureResponseBody(HttpContext context, Stream originalBodyStream, MemoryStream responseBodyStream)
    {
        try
        {
            responseBodyStream.Seek(0, SeekOrigin.Begin);
            var responseBody = await new StreamReader(responseBodyStream).ReadToEndAsync();
            responseBodyStream.Seek(0, SeekOrigin.Begin);

            // Copy response back to original stream
            await responseBodyStream.CopyToAsync(originalBodyStream);
            context.Response.Body = originalBodyStream;

            // Don't log large responses or sensitive data
            if (responseBody.Length > 5000)
            {
                return "[RESPONSE TOO LARGE]";
            }

            if (responseBody.Contains("token", StringComparison.OrdinalIgnoreCase) ||
                responseBody.Contains("password", StringComparison.OrdinalIgnoreCase))
            {
                return "[SENSITIVE DATA HIDDEN]";
            }

            return string.IsNullOrEmpty(responseBody) ? null : responseBody;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to capture response body");
            return null;
        }
    }
}
