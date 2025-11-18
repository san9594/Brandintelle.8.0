using Brandintelle.Application.DTOs.Cache;

namespace Brandintelle.Application.Interfaces.Services;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key) where T : class;
    Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null) where T : class;
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null) where T : class;
    Task RemoveAsync(string key);
    Task RemoveByPatternAsync(string pattern);
    
    // Redis-specific methods for user rights (using UserCode as key)
    Task<UserRightsCache?> GetUserRightsAsync(string userCode, string appCode);
    Task SetUserRightsAsync(string userCode, string appCode, UserRightsCache userRights, TimeSpan? expiration = null);
    Task<List<int>> GetDepartmentRightsAsync(string userCode);
    Task SetDepartmentRightsAsync(string userCode, List<int> departmentRights, TimeSpan? expiration = null);
    Task<List<int>> GetBrandRightsAsync(string userCode);
    Task SetBrandRightsAsync(string userCode, List<int> brandRights, TimeSpan? expiration = null);
    Task<List<int>> GetActivityRightsAsync(string userCode);
    Task SetActivityRightsAsync(string userCode, List<int> activityRights, TimeSpan? expiration = null);
    Task InvalidateUserCacheAsync(string userCode);
}
