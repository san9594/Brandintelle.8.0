namespace Brandintelle.Application.DTOs.Cache;

public class UserRightsCache
{
    public string UserId { get; set; } = string.Empty;
    public string AppCode { get; set; } = string.Empty;
    public string UserCode { get; set; } = string.Empty;
    public List<int> DepartmentRights { get; set; } = new();
    public List<int> BrandRights { get; set; } = new();
    public List<int> ActivityRights { get; set; } = new(); // Added ActivityRights
    public DateTime CachedAt { get; set; } = DateTime.UtcNow;
    public TimeSpan ExpiresIn { get; set; } = TimeSpan.FromHours(1);
}

public class CacheKeyBuilder
{
    // Use UserCode instead of UserId for Redis keys
    public static string UserRights(string userCode, string appCode) => $"user_rights:{userCode}:{appCode}";
    public static string DepartmentRights(string userCode) => $"dept_rights:{userCode}";
    public static string BrandRights(string userCode) => $"brand_rights:{userCode}";
    public static string ActivityRights(string userCode) => $"activity_rights:{userCode}";
    public static string UserProfile(string userCode) => $"user_profile:{userCode}";
}
