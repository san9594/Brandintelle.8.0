using Brandintelle.Application.Models;

namespace Brandintelle.Application.DTOs.Auth;

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public string UserCode { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string EmailId { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public List<string> Roles { get; set; } = new();
    public List<string> Permissions { get; set; } = new();

    // Additional properties for BI system compatibility
    public UserInfo? UserInfo { get; set; }
    public ModuleRights? ModuleRights { get; set; }
    public List<AppPermission> AppPermissions { get; set; } = new();
    public string AppCode { get; set; } = string.Empty;
    public string AppName { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;

    // User rights from Redis cache
    public List<int> DepartmentRights { get; set; } = new();
    public List<int> BrandRights { get; set; } = new();
    public int UserId { get; set; }
    public int? ProfileId { get; set; }

    // Additional profile information (like old token)
    public string AgencyGroupID { get; set; } = string.Empty;
    public string ProfileName { get; set; } = string.Empty;
    public bool AllowConfidential { get; set; } = false;
    public bool AllowVendorConfidentialUpload { get; set; } = false;
}
