using EmployeeManagementAPI.Models;

namespace EmployeeManagementAPI.Business.Interfaces;

public interface IEmployeeService
{
    Task<List<Employee>> GetAllAsync();

    Task<Employee?> GetByIdAsync(int id);

    Task<(int? EmployeeId, string? Error)> CreateAsync(Employee employee);

    Task<(bool Success, string? Error)> UpdateAsync(Employee employee);

    Task<bool> DeleteAsync(int id);
    //Background Crud Operations 
    Task<(int? EmployeeId, string? Error)> CreateWithBackgroundEmailAsync(Employee employee);

    Task<(bool Success, string? Error)> UpdateWithBackgroundEmailAsync(Employee employee);

    Task<bool> DeleteWithBackgroundEmailAsync(int id);
    // File Upload
    Task<bool> UploadProfileImageAsync(int employeeId, string imagePath);

    Task<List<Employee>> GetAllCachedAsync();
    Task<Employee?> GetByIdCachedAsync(int id);
}