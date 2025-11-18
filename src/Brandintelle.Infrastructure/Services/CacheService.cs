using Brandintelle.Application.DTOs.Cache;
using Brandintelle.Application.Interfaces.Services;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace Brandintelle.Infrastructure.Services;

public class CacheService : ICacheService
{
    private readonly IDistributedCache _distributedCache;
    private readonly ILogger<CacheService> _logger;

    public CacheService(IDistributedCache distributedCache, ILogger<CacheService> logger)
    {
        _distributedCache = distributedCache;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key) where T : class
    {
        try
        {
            var cachedValue = await _distributedCache.GetStringAsync(key);
            if (string.IsNullOrEmpty(cachedValue))
                return null;

            return JsonConvert.DeserializeObject<T>(cachedValue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting cached value for key: {Key}", key);
            return null;
        }
    }

    public async Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null) where T : class
    {
        try
        {
            var cachedValue = await _distributedCache.GetStringAsync(key);
            if (!string.IsNullOrEmpty(cachedValue))
            {
                var result = JsonConvert.DeserializeObject<T>(cachedValue);
                return result;
            }

            // If not in cache, use factory to get data and cache it
            var data = await factory();
            if (data != null)
            {
                await SetAsync(key, data, expiration);
            }
            return data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in cache get/set for key: {Key}", key);
            return await factory(); // Fallback to factory method
        }
    }


    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null) where T : class
    {
        try
        {
            var serializedValue = JsonConvert.SerializeObject(value);
            var options = new DistributedCacheEntryOptions();

            if (expiration.HasValue)
            {
                options.SetAbsoluteExpiration(expiration.Value);
            }
            else
            {
                options.SetAbsoluteExpiration(TimeSpan.FromHours(1)); // Default 1 hour
            }

            await _distributedCache.SetStringAsync(key, serializedValue, options);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting cached value for key: {Key}", key);
        }
    }

    public async Task RemoveAsync(string key)
    {
        try
        {
            await _distributedCache.RemoveAsync(key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing cached value for key: {Key}", key);
        }
    }

    public Task RemoveByPatternAsync(string pattern)
    {
        // Note: This is a simplified implementation
        // In a real Redis implementation, you would use Redis-specific commands
        _logger.LogWarning("RemoveByPatternAsync not fully implemented for distributed cache");
        return Task.CompletedTask;
    }

    // Redis-specific methods for user rights (using UserCode as key)
    public async Task<UserRightsCache?> GetUserRightsAsync(string userCode, string appCode)
    {
        var key = CacheKeyBuilder.UserRights(userCode, appCode);
        return await GetAsync<UserRightsCache>(key);
    }

    public async Task SetUserRightsAsync(string userCode, string appCode, UserRightsCache userRights, TimeSpan? expiration = null)
    {
        var key = CacheKeyBuilder.UserRights(userCode, appCode);
        await SetAsync(key, userRights, expiration ?? TimeSpan.FromHours(1));
    }

    public async Task<List<int>> GetDepartmentRightsAsync(string userCode)
    {
        var key = CacheKeyBuilder.DepartmentRights(userCode);
        var rights = await GetAsync<List<int>>(key);
        return rights ?? new List<int>();
    }

    public async Task SetDepartmentRightsAsync(string userCode, List<int> departmentRights, TimeSpan? expiration = null)
    {
        var key = CacheKeyBuilder.DepartmentRights(userCode);
        await SetAsync(key, departmentRights, expiration ?? TimeSpan.FromHours(1));
    }

    public async Task<List<int>> GetBrandRightsAsync(string userCode)
    {
        var key = CacheKeyBuilder.BrandRights(userCode);
        var rights = await GetAsync<List<int>>(key);
        return rights ?? new List<int>();
    }

    public async Task SetBrandRightsAsync(string userCode, List<int> brandRights, TimeSpan? expiration = null)
    {
        var key = CacheKeyBuilder.BrandRights(userCode);
        await SetAsync(key, brandRights, expiration ?? TimeSpan.FromHours(1));
    }

    public async Task<List<int>> GetActivityRightsAsync(string userCode)
    {
        var key = CacheKeyBuilder.ActivityRights(userCode);
        return await GetAsync<List<int>>(key) ?? new List<int>();
    }

    public async Task SetActivityRightsAsync(string userCode, List<int> activityRights, TimeSpan? expiration = null)
    {
        var key = CacheKeyBuilder.ActivityRights(userCode);
        await SetAsync(key, activityRights, expiration ?? TimeSpan.FromHours(1));
    }

    public async Task InvalidateUserCacheAsync(string userCode)
    {
        try
        {
            // Remove all user-related cache entries
            var keys = new[]
            {
                CacheKeyBuilder.DepartmentRights(userCode),
                CacheKeyBuilder.BrandRights(userCode),
                CacheKeyBuilder.ActivityRights(userCode),
                CacheKeyBuilder.UserProfile(userCode)
            };

            foreach (var key in keys)
            {
                await RemoveAsync(key);
            }

            _logger.LogInformation("Invalidated cache for user: {UserCode}", userCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error invalidating cache for user: {UserCode}", userCode);
        }
    }
}
