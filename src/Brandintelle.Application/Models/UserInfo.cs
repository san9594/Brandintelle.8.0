namespace Brandintelle.Application.Models;

public class UserInfo
{
    public int UserId { get; set; }
    public string UserCode { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? EmployeeName { get; set; }
    public int ProfileId { get; set; }
    public string ProfileName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime ValidUpto { get; set; }
    public bool ConfidentialSettingUpdate { get; set; }
    public bool AllowVendorConfidentialUpload { get; set; }
    public int? AgencyGroupID { get; set; }
    public string? BranchName { get; set; }
    public string? Designation { get; set; }
    public bool IsTestUser { get; set; }
    public string? UserType { get; set; }
}

public class ModuleRights
{
    public string ActivityRights { get; set; } = string.Empty;
    public List<string> ModuleRights_List { get; set; } = new();
    public List<string> BrandRights { get; set; } = new();
    public List<string> BranchRights { get; set; } = new();
    public List<int> DepartmentRights { get; set; } = new();
}

public class AppPermission
{
    public string AppCode { get; set; } = string.Empty;
    public string AppName { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? ProductName { get; set; }
}
