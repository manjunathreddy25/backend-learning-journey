
using EmployeeManagementAPI.Business.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeManagementAPI.Business;

public class CacheService : ICacheService
{
    private readonly IMemoryCache _cache;

    public CacheService(IMemoryCache cache)
    {
        _cache = cache;
    }

    public async Task<T?> GetOrCreateAsync<T>(
        string key,
        Func<Task<T?>> dataFactory,
        TimeSpan expiration)
    {
        if (_cache.TryGetValue(key, out T? cachedData))
        {
            return cachedData;
        }

        T? data = await dataFactory();

        if (data != null)
        {
            var options = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(expiration);

            _cache.Set(key, data, options);
        }

        return data;
    }

    public void Remove(string key)
    {
        _cache.Remove(key);
    }
}
