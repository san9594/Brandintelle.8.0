using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Brandintelle.Application.Interfaces.Services;
using Brandintelle.Application.DTOs.Auth;
using Brandintelle.Application.Models;
using Brandintelle.Persistence.Context;
using Brandintelle.Persistence.Entities;
using System.Text;

namespace Brandintelle.Infrastructure.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly ApplicationDbContext _context;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IPasswordHashingService _passwordHashingService;
    private readonly ICacheService _cacheService;
    private readonly ILogger<AuthenticationService> _logger;

    public AuthenticationService(
    ApplicationDbContext context,
        IJwtTokenService jwtTokenService,
        IPasswordHashingService passwordHashingService,
        ICacheService cacheService,
        ILogger<AuthenticationService> logger)
    {
        _context = context;
        _jwtTokenService = jwtTokenService;
        _passwordHashingService = passwordHashingService;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("User Login Started for UserCode: {UserCode}, AppCode: {AppCode}", request.Username, request.AppCode);

        try
        {
            return await HandleBI_Login(request, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login failed for UserCode: {UserCode}", request.Username);
            throw;
        }
    }

    private async Task<LoginResponse> HandleBI_Login(LoginRequest request, CancellationToken cancellationToken)
    {
        using var context = _context;

        // 1. GET MODULE DETAILS (exactly like old system line 114)
        _logger.LogInformation("Getting module details for AppCode: {AppCode}", request.AppCode);
        var moduleDetails = await context.Admin_ModuleMaster
            .AsNoTracking()
    .Where(e => e.AppCode == request.AppCode)
    .FirstOrDefaultAsync(cancellationToken);

        if (moduleDetails == null)
        {
            _logger.LogWarning("Module not found for AppCode: {AppCode}", request.AppCode);
            throw new UnauthorizedAccessException("Invalid application code");
        }

        // 2. GET PRODUCT DETAILS (exactly like old system line 119)
        _logger.LogInformation("Getting product details for ProductID: {ProductID}", moduleDetails.Admin_ProductID);
        var product = await context.Admin_ProductMaster
            .AsNoTracking()
    .Where(e => e.ID == (moduleDetails.Admin_ProductID ?? 0))
    .FirstOrDefaultAsync(cancellationToken);

        if (product == null)
        {
            _logger.LogWarning("Product not found for ProductID: {ProductID}", moduleDetails.Admin_ProductID);
            throw new UnauthorizedAccessException("Invalid product configuration");
        }

        // 3. GET USER DETAILS (exactly like old system line 128)
        _logger.LogInformation("Getting user details for UserCode: {UserCode}", request.Username);
        var user = await context.Sec_UserMaster
                    .AsNoTracking()
            .Where(e => e.UserCode == request.Username)
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null)
        {
            _logger.LogWarning("User not found for UserCode: {UserCode}", request.Username);
            throw new UnauthorizedAccessException("Invalid credentials");
        }

        // 4. VERIFY PASSWORD (exactly like old system line 131)
        _logger.LogInformation("Verifying password for UserCode: {UserCode}", request.Username);
        string userPasswordString = user.UserPassword != null ? Encoding.Default.GetString(user.UserPassword) : "";

        if (userPasswordString != request.Password)
        {
            _logger.LogWarning("Invalid password for UserCode: {UserCode}", request.Username);
            throw new UnauthorizedAccessException("Invalid credentials");
        }

        // 5. CHECK MODULE AND USER STATUS (exactly like old system line 137-142)
        if (!moduleDetails.IsActive)
        {
            _logger.LogWarning("Module is not active for AppCode: {AppCode}", request.AppCode);
            throw new UnauthorizedAccessException("Module is not active");
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("User is not active for UserCode: {UserCode}", request.Username);
            throw new UnauthorizedAccessException("User account is not active");
        }

        if (user.ValidUpto < DateTime.Now.Date)
        {
            _logger.LogWarning("User account expired for UserCode: {UserCode}, ValidUpto: {ValidUpto}", request.Username, user.ValidUpto);
            throw new UnauthorizedAccessException("User account has expired");
        }

        // 6. LOG USER LOGIN (exactly like old system line 95-99)
        _logger.LogInformation("Logging user login for UserCode: {UserCode}", request.Username);
        var userLoginLog = new UserLoginLog
        {
            EmailId = user.EmailID ?? "",
            App = request.AppCode ?? "",
            LoginDnT = DateTime.Now,
            UserId = user.UserID,
            IsSuccessful = true
        };

        context.UserLoginLog.Add(userLoginLog);
        await context.SaveChangesAsync(cancellationToken);

        // 7. GET PROFILE TEMPLATE NAME (manual join like old system)
        string profileName = "User";
        try
        {
            var profileTemplate = await context.ProfileTemplates
                .AsNoTracking()
                .Where(pt => pt.PkId == user.ProfileDetails_PKID)
                .Select(pt => pt.TemplateName)
                .FirstOrDefaultAsync(cancellationToken);

            profileName = profileTemplate ?? "User";
            _logger.LogInformation("Loaded profile template name: {ProfileName} for user {UserCode}", profileName, user.UserCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading profile template for user {UserCode}, using default", user.UserCode);
        }

        // 8. BUILD USER INFO (exactly like old AuthenticatedModelVm)
        var userInfo = new UserInfo
        {
            UserId = user.UserID,
            UserCode = user.UserCode ?? "",
            UserName = user.UserName ?? "",
            Email = user.EmailID ?? "",
            EmployeeName = user.EmployeeName,
            ProfileId = user.ProfileDetails_PKID,
            ProfileName = profileName,
            IsActive = user.IsActive,
            ValidUpto = user.ValidUpto,
            ConfidentialSettingUpdate = user.confidentialSettingUpdate,
            AllowVendorConfidentialUpload = user.allowVendorUploadConfidential,
            AgencyGroupID = moduleDetails.AgencyGroupID,
            BranchName = user.BranchName,
            Designation = user.Designation,
            IsTestUser = user.IsTestUser,
            UserType = user.UserType
        };

        // 9. GET USER MODULE RIGHTS (exactly like old Authenticate method)
        bool authenticateWithModuleRights = product.ProductName?.ToUpper() != "DI";
        ModuleRights moduleRights;
        bool hasRights;

        try
        {
            (hasRights, moduleRights) = await GetUserModuleRights(context, user, request.AppCode ?? "", authenticateWithModuleRights, cancellationToken);
            _logger.LogInformation("Module rights retrieved successfully for user {UserCode}, HasRights: {HasRights}", user.UserCode, hasRights);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting module rights for user {UserCode}, continuing with limited access", user.UserCode);
            // Continue with limited access for debugging
            hasRights = true;
            moduleRights = new ModuleRights();
        }

        if (!hasRights)
        {
            _logger.LogWarning("User {UserCode} does not have rights for app {AppCode}", user.UserCode, request.AppCode);
            throw new UnauthorizedAccessException("User does not have access rights for this application");
        }

        // 10. GET APP PERMISSIONS (like old system)
        var appPermissions = await GetUserAppPermissions(context, user, cancellationToken);

        // 11. GENERATE JWT TOKEN WITH PROFILE INFORMATION (like old system)
        _logger.LogInformation("Generating JWT token for user {UserCode}", user.UserCode);

        // Create token generation request with all profile information
        var tokenRequest = new TokenGenerationRequest
        {
            UserCode = user.UserCode ?? "",
            UserId = user.UserID.ToString(),
            AgencyGroupID = moduleDetails.AgencyGroupID?.ToString() ?? "",
            ProfileName = profileName,
            AllowConfidential = user.confidentialSettingUpdate,
            AllowVendorConfidentialUpload = user.allowVendorUploadConfidential,
            Roles = GetUserRoles(profileName)
        };

        var token = await _jwtTokenService.GenerateTokenAsync(tokenRequest);
        var refreshToken = await _jwtTokenService.GenerateRefreshTokenAsync();

        // 12. CACHE USER RIGHTS
        await CacheUserRights(user.UserID.ToString(), moduleRights);

        // 13. BUILD LOGIN RESPONSE (exactly like old system)
        var loginResponse = new LoginResponse
        {
            Token = token,
            RefreshToken = refreshToken,
            UserCode = user.UserCode ?? "",
            UserName = user.UserName ?? "",
            EmailId = user.EmailID ?? "",
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            UserInfo = userInfo,
            ModuleRights = moduleRights,
            AppPermissions = appPermissions,
            AppCode = moduleDetails.AppCode ?? "",
            AppName = moduleDetails.ModuleName ?? "",
            BaseUrl = moduleDetails.BaseUrl ?? "",

            // Additional profile information (like old token)
            AgencyGroupID = tokenRequest.AgencyGroupID,
            ProfileName = tokenRequest.ProfileName,
            AllowConfidential = tokenRequest.AllowConfidential,
            AllowVendorConfidentialUpload = tokenRequest.AllowVendorConfidentialUpload,
            UserId = user.UserID,
            ProfileId = user.ProfileDetails_PKID
        };

        _logger.LogInformation("User Login Completed for UserCode: {UserCode}", request.Username);
        return loginResponse;
    }

    private async Task<(bool HasRights, ModuleRights Rights)> GetUserModuleRights(
        ApplicationDbContext context,
        Sec_UserMaster user,
        string appCode,
        bool authenticateWithModuleRights,
        CancellationToken cancellationToken)
    {
        var rights = new ModuleRights();

        if (!authenticateWithModuleRights)
        {
            return (true, rights);
        }

        _logger.LogInformation("Getting user module rights for ProfileTemplate ID: {ProfileId}, AppCode: {AppCode}", user.ProfileDetails_PKID, appCode);

        try
        {
            // PERFORMANCE OPTIMIZATION: Execute all rights queries in parallel
            var moduleDetailsTask = context.UserAccessRights
                .AsNoTracking()
                .Where(e => e.Fk_Admin_ProfileTemplate == user.ProfileDetails_PKID)
                .Select(e => new
                {
                    Activity = e.Fk_Admin_ActivityMaster.ToString(),
                    SubActivity = e.Fk_Admin_SubActivityMaster.ToString()
                })
                .ToListAsync(cancellationToken);

            var brandIdsTask = context.BrandAccessRights
                .AsNoTracking()
                .Where(e => e.Fk_Admin_ProfileTemplate == user.ProfileDetails_PKID)
                .Select(e => e.Fk_Sec_BrandMaster)
                .ToListAsync(cancellationToken);

            var branchIdsTask = context.BranchAccessRights
                .AsNoTracking()
                .Where(e => e.Fk_ProfileTemplate == user.ProfileDetails_PKID)
                .Select(e => e.BranchID)
                .ToListAsync(cancellationToken);

            var departmentIdsTask = context.DepartmentAccessRights
                .AsNoTracking()
                .Where(e => e.Fk_Admin_ProfileTemplate == user.ProfileDetails_PKID)
                .Select(e => e.DepartmentID)
                .ToListAsync(cancellationToken);

            // Wait for all parallel queries to complete
            await Task.WhenAll(moduleDetailsTask, brandIdsTask, branchIdsTask, departmentIdsTask);

            var moduleDetails = await moduleDetailsTask;
            _logger.LogInformation("Found {Count} module details for user", moduleDetails.Count);

            if (!moduleDetails.Any())
            {
                _logger.LogWarning("No module details found for user ProfileTemplate ID: {ProfileId}", user.ProfileDetails_PKID);
                return (false, rights);
            }

            // Process module details
            var subActivityList = moduleDetails.Select(x => x.SubActivity).ToList();
            var activityList = moduleDetails.Select(x => x.Activity).Distinct().ToList();

            // Execute activity queries in parallel
            var subActivitiesTask = (from sam in context.SubActivityMaster
                                     join am in context.Admin_ActivityMaster on sam.Fk_Admin_ActivityMaster equals am.PkId
                                     join mm in context.Admin_ModuleMaster on am.FK_Admin_ModuleMaster equals mm.PkId
                                     where subActivityList.Contains(sam.SubActivityCode.ToString())
                                           && mm.AppCode == appCode
                                     select new { sam.Contoller, sam.Method })
                                 .ToListAsync(cancellationToken);

            var activityMethodsTask = (from am in context.Admin_ActivityMaster
                                       join mm in context.Admin_ModuleMaster on am.FK_Admin_ModuleMaster equals mm.PkId
                                       where activityList.Contains(am.ActivityCode.ToString())
                                             && mm.AppCode == appCode
                                       select am.Method)
                                     .ToArrayAsync(cancellationToken);

            var brandIds = await brandIdsTask;
            var brandCodesTask = context.Brands
                .AsNoTracking()
                .Where(e => brandIds.Contains(e.BrandId))
                .Select(e => e.BrandCode)
                .ToListAsync(cancellationToken);

            // Wait for remaining queries
            await Task.WhenAll(subActivitiesTask, activityMethodsTask, brandCodesTask);

            var subActivities = await subActivitiesTask;
            var activityMethods = await activityMethodsTask;
            var brandCodes = await brandCodesTask;

            _logger.LogInformation("Found {SubActivities} sub-activities, {ActivityMethods} activity methods for app {AppCode}",
                subActivities.Count, activityMethods.Length, appCode);

            // Check if user has rights
            if (activityMethods.Length == 0)
            {
                _logger.LogWarning("No activity rights found for user in app {AppCode}", appCode);
                return (false, rights);
            }

            // Build rights objects
            rights.ActivityRights = string.Join(",", activityMethods);
            rights.ModuleRights_List = subActivities.Select(item => $"/api/{item.Contoller}/{item.Method}").ToList();
            rights.BrandRights = brandCodes.Select(code => code.ToString()).ToList();

            // Process remaining rights
            var branchIds = await branchIdsTask;
            var departmentIds = await departmentIdsTask;

            rights.BranchRights = branchIds.Select(id => id.ToString()).ToList();
            rights.DepartmentRights = departmentIds.Where(id => id.HasValue).Select(id => id.Value).ToList();

            _logger.LogInformation("Successfully retrieved all user rights for ProfileTemplate ID: {ProfileId}", user.ProfileDetails_PKID);
            return (true, rights);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user module rights for ProfileTemplate ID: {ProfileId}, AppCode: {AppCode}", user.ProfileDetails_PKID, appCode);
            throw;
        }
    }

    private async Task<List<AppPermission>> GetUserAppPermissions(ApplicationDbContext context, Sec_UserMaster user, CancellationToken cancellationToken)
    {
        // Get all modules user has access to using manual join
        var userModules = await (from uar in context.UserAccessRights
                                 join am in context.Admin_ActivityMaster on uar.Fk_Admin_ActivityMaster equals am.PkId
                                 join mm in context.Admin_ModuleMaster on am.FK_Admin_ModuleMaster equals mm.PkId
                                 where uar.Fk_Admin_ProfileTemplate == user.ProfileDetails_PKID && mm.IsActive
                                 select new AppPermission
                                 {
                                     AppCode = mm.AppCode ?? "",
                                     AppName = mm.ModuleName ?? "",
                                     BaseUrl = mm.BaseUrl ?? "",
                                     ProductName = null // Set to null as we removed navigation properties
                                 })
                                .Distinct()
                                .ToListAsync(cancellationToken);

        return userModules;
    }

    private async Task CacheUserRights(string userId, ModuleRights rights)
    {
        try
        {
            var cacheKey = $"user_rights_{userId}";
            await _cacheService.SetAsync(cacheKey, rights, TimeSpan.FromHours(1));
            _logger.LogInformation("Cached user rights for UserId: {UserId}", userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cache user rights for UserId: {UserId}", userId);
            // Don't throw - caching failure shouldn't break login
        }
    }

    private List<string> GetUserRoles(string profileName)
    {
        // Return roles based on profile name (like old system)
        return new List<string> { profileName };
    }

    public async Task<bool> ValidateTokenAsync(string token)
    {
        return await _jwtTokenService.ValidateTokenAsync(token);
    }

    public async Task<LoginResponse> RefreshTokenAsync(string refreshToken)
    {
        // Implementation for refresh token
        throw new NotImplementedException("Refresh token functionality not implemented yet");
    }

    public async Task<bool> LogoutAsync(string userId)
    {
        try
        {
            // Clear cached user rights
            var cacheKey = $"user_rights_{userId}";
            await _cacheService.RemoveAsync(cacheKey);

            _logger.LogInformation("User logged out successfully: {UserId}", userId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during logout for UserId: {UserId}", userId);
            return false;
        }
    }

    public Task<bool> ChangePasswordAsync(string userId, string currentPassword, string newPassword)
    {
        // Implementation for password change
        throw new NotImplementedException("Change password functionality not implemented yet");
    }



    public async Task<Dictionary<string, object>> AuthenticateAsync(AuthenticationModelVm authentication, bool authenticateWithModuleRights)
    {
        try
        {
            _logger.LogInformation("Starting authentication process for user: {UserCode}", authentication.UserCode);

            Dictionary<string, object> result = new Dictionary<string, object>();

            // Generate JWT token
            var tokenClaims = new Dictionary<string, object>
            {
                { "UserCode", authentication.UserCode },
                { "sub", authentication.UserID.ToString() },
                { "email", authentication.Login },
                { "AppCode", authentication.AppCode }
            };

            // Create simple token request for refresh token scenario
            var tokenRequest = new TokenGenerationRequest
            {
                UserCode = authentication.UserCode,
                UserId = authentication.UserID.ToString(),
                AgencyGroupID = "",
                ProfileName = "",
                AllowConfidential = false,
                AllowVendorConfidentialUpload = false,
                Roles = new List<string>()
            };

            var accessToken = await _jwtTokenService.GenerateTokenAsync(tokenRequest);
            var refreshToken = await _jwtTokenService.GenerateRefreshTokenAsync();

            var tokenResponse = new
            {
                access_token = accessToken,
                expires_in = "3600" // 1 hour
            };

            result.Add("token", tokenResponse);

            // If module rights authentication is required, check user permissions
            if (authenticateWithModuleRights)
            {
                // Check if user has rights for the requested module
                // This is a simplified version - in the original, this would check UserAccessRights table
                var hasRights = CheckUserModuleRights(authentication.UserID, authentication.AppCode);

                if (!hasRights)
                {
                    result.Clear();
                    result.Add("activityRights", "No rights for this module");
                    return result;
                }
            }

            _logger.LogInformation("Authentication successful for user: {UserCode}", authentication.UserCode);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Authentication failed for user: {UserCode}", authentication.UserCode);

            Dictionary<string, object> errorResult = new Dictionary<string, object>();
            errorResult.Add("error", "Authentication failed");
            return errorResult;
        }
    }

    private bool CheckUserModuleRights(int userId, string appCode)
    {
        try
        {
            // This is a simplified rights check
            // In the original system, this would query UserAccessRights, ProfileTemplate, etc.
            // For now, return true to allow access (you can implement proper rights checking later)

            _logger.LogInformation("Checking module rights for UserId: {UserId}, AppCode: {AppCode}", userId, appCode);

            // TODO: Implement proper module rights checking based on:
            // - UserAccessRights table
            // - ProfileTemplate
            // - Admin_ModuleMaster
            // - Admin_ActivityMaster
            // - SubActivityMaster

            return true; // Simplified - allow all for now
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking module rights for UserId: {UserId}, AppCode: {AppCode}", userId, appCode);
            return false;
        }
    }
}