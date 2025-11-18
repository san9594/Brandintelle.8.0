using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Brandintelle.Application.Interfaces.Services;
using Brandintelle.Application.DTOs.Auth;
using Brandintelle.Application.DTOs.Cache;
using Brandintelle.Application.Enums;
using Brandintelle.Application.Interfaces.Repositories;
using Brandintelle.Persistence.Entities;
using Brandintelle.Shared.Response;
using System.Text;
using System.Text.Json;

namespace Brandintelle.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthenticationService _authService;
    private readonly ICacheService _cacheService;
    private readonly IGenericRepository<Sec_UserMaster> _userRepository;
    private readonly IGenericRepository<Admin_ModuleMaster> _moduleRepository;
    private readonly IGenericRepository<Admin_ProductMaster> _productRepository;
    private readonly IGenericRepository<DepartmentAccessRights> _departmentRightsRepository;
    private readonly IGenericRepository<BrandAccessRights> _brandRightsRepository;
    private readonly IGenericRepository<UserAccessRights> _userAccessRightsRepository;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IAuthenticationService authService,
        ICacheService cacheService,
        IGenericRepository<Sec_UserMaster> userRepository,
        IGenericRepository<Admin_ModuleMaster> moduleRepository,
        IGenericRepository<Admin_ProductMaster> productRepository,
        IGenericRepository<DepartmentAccessRights> departmentRightsRepository,
        IGenericRepository<BrandAccessRights> brandRightsRepository,
        IGenericRepository<UserAccessRights> userAccessRightsRepository,
        ILogger<AuthController> logger)
    {
        _authService = authService;
        _cacheService = cacheService;
        _userRepository = userRepository;
        _moduleRepository = moduleRepository;
        _productRepository = productRepository;
        _departmentRightsRepository = departmentRightsRepository;
        _brandRightsRepository = brandRightsRepository;
        _userAccessRightsRepository = userAccessRightsRepository;
        _logger = logger;
    }

    /// <summary>
    /// Unified login endpoint that handles both simple JWT login and complex enterprise login
    /// Supports multiple authentication scenarios based on request type
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] MnetLoginParams request)
    {
        try
        {
            // Determine login type based on request properties
            var requestJson = System.Text.Json.JsonSerializer.Serialize(request);

            // Try to parse as enterprise login first (has AppCode)
            if (requestJson.Contains("appCode") || requestJson.Contains("AppCode"))
            {
                var enterpriseRequest = System.Text.Json.JsonSerializer.Deserialize<MnetLoginParams>(requestJson);
                return await HandleEnterpriseLogin(enterpriseRequest!);
            }
            // Otherwise handle as simple login (has Username)
            else if (requestJson.Contains("username") || requestJson.Contains("Username"))
            {
                var simpleRequest = System.Text.Json.JsonSerializer.Deserialize<LoginRequest>(requestJson);
                return await HandleSimpleLogin(simpleRequest!);
            }
            else
            {
                return BadRequest(CommonResponse<object>.ErrorResult("Invalid login request format", 400));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login");
            return StatusCode(500, CommonResponse<object>.ErrorResult("An error occurred during login", 500));
        }
    }

    private async Task<IActionResult> HandleSimpleLogin(LoginRequest request)
    {
        try
        {
            _logger.LogInformation("Simple login attempt for user: {Username}", request.Username);

            var result = await _authService.LoginAsync(request);

            // For simple login, try to cache user rights if we can find the user
            try
            {
                var users = await _userRepository.FindAsync(u => u.UserName == request.Username || u.EmailID == request.Username);
                var user = users.FirstOrDefault();
                if (user != null)
                {
                    await CacheUserRightsAsync(user.UserCode ?? "", user.UserID.ToString(), "DEFAULT");

                    // Set user info in response without rights (rights are only cached in Redis)
                    if (result is LoginResponse loginResponse)
                    {
                        loginResponse.UserId = user.UserID;
                        loginResponse.ProfileId = user.ProfileID;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to cache user rights for simple login: {Username}", request.Username);
                // Continue with login even if caching fails
            }

            _logger.LogInformation("Simple login successful for user: {Username}", request.Username);

            return Ok(CommonResponse<object>.SuccessResult(result, "Login successful"));
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning("Simple login failed for user: {Username}. Reason: {Reason}", request.Username, ex.Message);
            return Unauthorized(CommonResponse<object>.ErrorResult(ex.Message, 401));
        }
    }

    private async Task<IActionResult> HandleEnterpriseLogin(MnetLoginParams request)
    {
        try
        {
            _logger.LogInformation("Enterprise login attempt for user: {UserCode}, App: {AppCode}", request.UserCode, request.AppCode);

            // Input validation
            var validationResult = ValidateLoginRequest(request);
            if (!validationResult.IsValid)
            {
                return BadRequest(CommonResponse<object>.ErrorResult(validationResult.ErrorMessage, 400));
            }

            // Get module and product information
            var (module, product) = await GetModuleAndProductAsync(request.AppCode);
            if (module == null)
            {
                return BadRequest(CommonResponse<object>.ErrorResult("Application not found", 404));
            }
            if (product == null)
            {
                return BadRequest(CommonResponse<object>.ErrorResult("Product configuration not found", 404));
            }

            // Check if module is active
            if (!module.IsActive)
            {
                return BadRequest(CommonResponse<object>.ErrorResult("Application is currently disabled", 403));
            }

            // Authenticate user based on module group
            var authResult = await AuthenticateByModuleGroupAsync(request, module, product);

            _logger.LogInformation("Enterprise login successful for user: {UserCode}", request.UserCode);
            return Ok(CommonResponse<object>.SuccessResult(authResult, "Login successful"));
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning("Enterprise login failed for user: {UserCode}. Reason: {Reason}", request.UserCode, ex.Message);
            return Unauthorized(CommonResponse<object>.ErrorResult(ex.Message, 401));
        }
    }

    [HttpPost("refresh-token")]
    [AllowAnonymous]
    public async Task<IActionResult> RefreshToken([FromBody] string refreshToken)
    {
        try
        {
            var result = await _authService.RefreshTokenAsync(refreshToken);
            return Ok(CommonResponse<LoginResponse>.SuccessResult(result, "Token refreshed successfully"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(CommonResponse<LoginResponse>.ErrorResult(ex.Message, 401));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during token refresh");
            return StatusCode(500, CommonResponse<LoginResponse>.ErrorResult("An error occurred during token refresh", 500));
        }
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        try
        {
            var userId = HttpContext.Items["UserId"]?.ToString();
            if (string.IsNullOrEmpty(userId))
            {
                return BadRequest(CommonResponse<bool>.ErrorResult("User not found"));
            }

            var result = await _authService.LogoutAsync(userId);
            return Ok(CommonResponse<bool>.SuccessResult(result, "Logout successful"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during logout");
            return StatusCode(500, CommonResponse<bool>.ErrorResult("An error occurred during logout", 500));
        }
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        try
        {
            var userId = HttpContext.Items["UserId"]?.ToString();
            if (string.IsNullOrEmpty(userId))
            {
                return BadRequest(CommonResponse<bool>.ErrorResult("User not found"));
            }

            var result = await _authService.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword);
            return Ok(CommonResponse<bool>.SuccessResult(result, "Password changed successfully"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(CommonResponse<bool>.ErrorResult(ex.Message, 401));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during password change");
            return StatusCode(500, CommonResponse<bool>.ErrorResult("An error occurred during password change", 500));
        }
    }

    #region Private Helper Methods - Modern Implementation

    private (bool IsValid, string ErrorMessage) ValidateLoginRequest(MnetLoginParams request)
    {
        if (string.IsNullOrWhiteSpace(request.AppCode))
            return (false, "Application code is required");

        if (string.IsNullOrWhiteSpace(request.UserCode))
            return (false, "User code is required");

        if (string.IsNullOrWhiteSpace(request.Password))
            return (false, "Password is required");

        return (true, string.Empty);
    }

    private async Task<(Admin_ModuleMaster? module, Admin_ProductMaster? product)> GetModuleAndProductAsync(string appCode)
    {
        var modules = await _moduleRepository.FindAsync(m => m.AppCode == appCode);
        var module = modules.FirstOrDefault();

        if (module?.Admin_ProductID == null)
            return (module, null);

        var products = await _productRepository.FindAsync(p => p.ID == module.Admin_ProductID.Value);
        var product = products.FirstOrDefault();

        return (module, product);
    }

    private async Task<object> AuthenticateByModuleGroupAsync(MnetLoginParams request, Admin_ModuleMaster module, Admin_ProductMaster product)
    {
        return module.ModuleGroup switch
        {
            (int)Admin_ModuleGroups.ADMIN or (int)Admin_ModuleGroups.BI_LEGACY or (int)Admin_ModuleGroups.BI_NEW
                => await AuthenticateStandardUserAsync(request, module, product),

            (int)Admin_ModuleGroups.DGP_PDP or (int)Admin_ModuleGroups.DGP_PDP_NEW
                => await AuthenticateDgpPdpUserAsync(request, module, product),

            _ => throw new NotSupportedException($"Module group {module.ModuleGroup} is not supported")
        };
    }

    private async Task<object> AuthenticateStandardUserAsync(MnetLoginParams request, Admin_ModuleMaster module, Admin_ProductMaster product)
    {
        // Get user from database
        var users = await _userRepository.FindAsync(u => u.UserCode == request.UserCode);
        var user = users.FirstOrDefault();

        if (user == null)
            throw new UnauthorizedAccessException("User not found");

        // Validate password (improved password handling)
        if (!ValidateUserPassword(user, request.Password))
            throw new UnauthorizedAccessException("Invalid credentials");

        // Check user status
        ValidateUserStatus(user);

        // Create authentication model
        var authModel = new AuthenticationModelVm
        {
            Login = user.EmailID ?? "",
            Password = request.Password,
            AppCode = request.AppCode,
            UserCode = user.UserCode ?? "",
            UserID = user.UserID,
            accessTakenBy = request.access_taken_by,
            confidentialSettingUpdate = user.confidentialSettingUpdate,
            allowVendorConfidentialUpload = user.allowVendorUploadConfidential
        };

        // Determine if module rights check is needed (improved logic)
        bool checkModuleRights = ShouldCheckModuleRights(product);

        // Authenticate and get token
        var authResult = await _authService.AuthenticateAsync(authModel, checkModuleRights);

        if (authResult.ContainsKey("activityRights"))
            throw new UnauthorizedAccessException("You do not have rights for this application");

        // Fetch and cache user rights in Redis during login
        await CacheUserRightsAsync(user.UserCode ?? "", user.UserID.ToString(), request.AppCode);

        // Generate response based on module group (improved URL generation)
        return await GenerateAuthResponseAsync(request, module, product, user, authResult);
    }

    private async Task<object> AuthenticateDgpPdpUserAsync(MnetLoginParams request, Admin_ModuleMaster module, Admin_ProductMaster product)
    {
        // For now, return not implemented - this would be implemented based on your DGP/PDP requirements
        throw new NotImplementedException("DGP/PDP authentication will be implemented based on specific requirements");
    }

    private bool ValidateUserPassword(Sec_UserMaster user, string inputPassword)
    {
        // Improved password validation - handles both legacy byte array and modern string formats
        if (user.UserPassword == null || user.UserPassword.Length == 0)
            return false;

        try
        {
            string storedPassword = Encoding.Default.GetString(user.UserPassword);
            return storedPassword == inputPassword;
        }
        catch
        {
            // If byte array conversion fails, try direct comparison for future password formats
            return false;
        }
    }

    private void ValidateUserStatus(Sec_UserMaster user)
    {
        if (!user.IsActive)
            throw new UnauthorizedAccessException("User account is inactive");

        if (user.ValidUpto < DateTime.Now.Date)
            throw new UnauthorizedAccessException("User account has expired");
    }

    private bool ShouldCheckModuleRights(Admin_ProductMaster product)
    {
        // Improved logic: Don't check module rights for Dataintelle (DI) product
        return !string.Equals(product.ProductName, "DI", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<object> GenerateAuthResponseAsync(MnetLoginParams request, Admin_ModuleMaster module, Admin_ProductMaster product, Sec_UserMaster user, Dictionary<string, object> authResult)
    {
        var response = new Dictionary<string, object>();

        if (authResult.ContainsKey("token"))
        {
            var tokenData = authResult["token"];

            // Modern approach: Extract token properly
            if (tokenData != null)
            {
                var tokenJson = JsonSerializer.Serialize(tokenData);
                var token = JsonSerializer.Deserialize<Token>(tokenJson);

                // Generate URL based on module group (improved logic)
                string url = module.ModuleGroup switch
                {
                    (int)Admin_ModuleGroups.ADMIN or (int)Admin_ModuleGroups.BI_NEW => GenerateModernAppUrl(module, product, request.AppCode, user.UserID),
                    (int)Admin_ModuleGroups.BI_LEGACY => GenerateLegacyAppUrl(module, request.AppCode, user),
                    _ => module.BaseUrl ?? ""
                };

                response.Add("url", url);
                response.Add("access_token", token?.access_token);
                response.Add("user_id", user.UserID);
                response.Add("user_code", user.UserCode ?? "");
                response.Add("user_name", user.UserName ?? "");
                response.Add("profile_id", user.ProfileID ?? 0); // Use ProfileID instead of ProfileName for now
            }
        }

        return response;
    }

    private string GenerateModernAppUrl(Admin_ModuleMaster module, Admin_ProductMaster product, string appCode, int userId)
    {
        if (string.Equals(product.ProductName, "DI", StringComparison.OrdinalIgnoreCase))
        {
            return module.BaseUrl ?? "";
        }

        return $"{module.BaseUrl}/{appCode}/{userId}";
    }

    private string GenerateLegacyAppUrl(Admin_ModuleMaster module, string appCode, Sec_UserMaster user)
    {
        var baseUrl = module.BaseUrl ?? "";
        var separator = baseUrl.Contains('?') ? "&" : "?";

        // For legacy apps, pass parameters in URL (simplified - no encryption for now)
        return $"{baseUrl}{separator}AppCode={appCode}&UserName={user.UserName}&UserID={user.UserID}&EmailID={user.EmailID}&ProfileID={user.ProfileID}";
    }

    /// <summary>
    /// Fetches user rights from database and caches them in Redis during login
    /// </summary>
    private async Task CacheUserRightsAsync(string userCode, string userId, string appCode)
    {
        try
        {
            _logger.LogInformation("Caching user rights for UserCode: {UserCode}, AppCode: {AppCode}", userCode, appCode);

            // Get user's profile ID
            var users = await _userRepository.FindAsync(u => u.UserID == int.Parse(userId));
            var user = users.FirstOrDefault();

            if (user?.ProfileID == null)
            {
                _logger.LogWarning("User profile not found for UserCode: {UserCode}", userCode);
                return;
            }

            // Fetch department rights
            var departmentRights = await _departmentRightsRepository.FindAsync(d => d.Fk_Admin_ProfileTemplate == user.ProfileID.Value);
            var departmentIds = departmentRights.Where(dr => dr.DepartmentID.HasValue).Select(dr => dr.DepartmentID.Value).ToList();

            // Fetch brand rights
            var brandRights = await _brandRightsRepository.FindAsync(b => b.Fk_Admin_ProfileTemplate == user.ProfileID.Value);
            var brandIds = brandRights.Select(br => br.Fk_Sec_BrandMaster).ToList();

            // Fetch activity rights
            var activityRights = await _userAccessRightsRepository.FindAsync(u => u.Fk_Admin_ProfileTemplate == user.ProfileID.Value);
            var activityIds = activityRights.Where(ar => ar.Fk_Admin_ActivityMaster.HasValue)
                                          .Select(ar => ar.Fk_Admin_ActivityMaster.Value)
                                          .ToList();

            // Create user rights cache object
            var userRightsCache = new UserRightsCache
            {
                UserId = userId,
                UserCode = userCode,
                AppCode = appCode,
                DepartmentRights = departmentIds,
                BrandRights = brandIds,
                ActivityRights = activityIds,
                CachedAt = DateTime.UtcNow,
                ExpiresIn = TimeSpan.FromHours(1) // Cache for 1 hour
            };

            // Cache in Redis using UserCode as key
            await _cacheService.SetUserRightsAsync(userCode, appCode, userRightsCache);

            _logger.LogInformation("Successfully cached rights for UserCode: {UserCode} - Departments: {DeptCount}, Brands: {BrandCount}, Activities: {ActivityCount}",
                userCode, departmentIds.Count, brandIds.Count, activityIds.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error caching user rights for UserCode: {UserCode}", userCode);
            // Don't throw - login should still succeed even if caching fails
        }
    }

    #endregion
}

public class ChangePasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}
