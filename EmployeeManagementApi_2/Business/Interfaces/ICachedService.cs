
namespace EmployeeManagementAPI.Business.Interfaces;

public interface ICacheService
{
    Task<T?> GetOrCreateAsync<T>(
        string key,
        Func<Task<T?>> dataFactory,
        TimeSpan expiration);

    void Remove(string key);
}
