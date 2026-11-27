using EmployeeManagementAPI.Business.Interfaces;
using EmployeeManagementAPI.Models;
using EmployeeManagementAPI.Repository.Interfaces;
using EmployeeManagementAPI.BackgroundTasks;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeManagementAPI.Business;

public class EmployeeService : IEmployeeService
{

    private readonly IEmployeeRepository _employeeRepository;
    private readonly ILogger<EmployeeService> _logger;
    private readonly IEmailService _emailService;
    private readonly EmailQueue _emailQueue;
    private readonly IMemoryCache _cache;
    private readonly ICacheService _cacheService;

    public EmployeeService(
    IEmployeeRepository employeeRepository,
    ILogger<EmployeeService> logger,
    IEmailService emailService,
    EmailQueue emailQueue,
    IMemoryCache cache,
    ICacheService cacheService)
    {
        _employeeRepository = employeeRepository;
        _logger = logger;
        _emailService = emailService;
        _emailQueue = emailQueue;
        _cache = cache;
        _cacheService = cacheService;
    }

    public async Task<List<Employee>> GetAllAsync()
    {
        return await _employeeRepository.GetAllAsync();
    }

    public async Task<Employee?> GetByIdAsync(int id)
    {
        return await _employeeRepository.GetByIdAsync(id);
    }


    public async Task<(int? EmployeeId, string? Error)> CreateAsync(Employee employee)
    {
        _logger.LogInformation(
            "Creating employee with email: {Email}",
            employee.Email);

        bool departmentExists =
            await _employeeRepository.DepartmentExistsAsync(employee.DepartmentId);

        if (!departmentExists)
        {
            _logger.LogWarning(
                "Department with ID {DepartmentId} was not found.",
                employee.DepartmentId);

            return (null, "Department not found");
        }

        int employeeId =
            await _employeeRepository.InsertAsync(employee);

        _logger.LogInformation(
            "Employee created successfully. EmployeeId: {EmployeeId}",
            employeeId);

        // Send welcome email
        try
        {
            await _emailService.SendEmailAsync(
                employee.Email,
                "Welcome to Employee Management System",
                $"Hello {employee.Name},\n\n" +
                "Your employee account has been created successfully.\n\n" +
                "Welcome to our organization!"
            );

            _logger.LogInformation(
                "Welcome email sent successfully to {Email}",
                employee.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Employee {EmployeeId} was created, but welcome email failed.",
                employeeId);
        }

        return (employeeId, null);
    }

    public async Task<(int? EmployeeId, string? Error)> CreateWithBackgroundEmailAsync(Employee employee)
    {
        _logger.LogInformation(
            "Creating employee with email: {Email}",
            employee.Email);

        bool departmentExists =
            await _employeeRepository.DepartmentExistsAsync(employee.DepartmentId);

        if (!departmentExists)
        {
            _logger.LogWarning(
                "Department with ID {DepartmentId} was not found.",
                employee.DepartmentId);

            return (null, "Department not found");
        }

        int employeeId =
            await _employeeRepository.InsertAsync(employee);

        _logger.LogInformation(
            "Employee created successfully. EmployeeId: {EmployeeId}",
            employeeId);

        // Queue welcome email for background processing
        try
        {
            await _emailQueue.QueueEmailAsync(new EmailJob
            {
                ToEmail = employee.Email,
                Subject = "Welcome to Employee Management System",
                Body = $"Hello {employee.Name},\n\n" +
                       "Your employee account has been created successfully.\n\n" +
                       "Welcome to our organization!"
            });

            _logger.LogInformation(
                "Welcome email queued successfully for {Email}",
                employee.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Employee {EmployeeId} was created, but welcome email could not be queued.",
                employeeId);
        }

        return (employeeId, null);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(Employee employee)
    {
        var existingEmployee =
            await _employeeRepository.GetByIdAsync(employee.Id);

        if (existingEmployee == null)
        {
            return (false, "Employee not found");
        }

        bool departmentExists =
            await _employeeRepository.DepartmentExistsAsync(employee.DepartmentId);

        if (!departmentExists)
        {
            return (false, "Department not found");
        }

        existingEmployee.Name = employee.Name;
        existingEmployee.Email = employee.Email;
        existingEmployee.Salary = employee.Salary;
        existingEmployee.DepartmentId = employee.DepartmentId;

        bool updated =
            await _employeeRepository.UpdateAsync(existingEmployee);

        return (updated, updated ? null : "Employee update failed");
    }

    public async Task<(bool Success, string? Error)> UpdateWithBackgroundEmailAsync(Employee employee)
    {
        var existingEmployee =
            await _employeeRepository.GetByIdAsync(employee.Id);

        if (existingEmployee == null)
        {
            return (false, "Employee not found");
        }

        bool departmentExists =
            await _employeeRepository.DepartmentExistsAsync(employee.DepartmentId);

        if (!departmentExists)
        {
            return (false, "Department not found");
        }

        // Store existing details before updating
        string recipientEmail = existingEmployee.Email;
        string employeeName = employee.Name;

        // Update employee details
        existingEmployee.Name = employee.Name;
        existingEmployee.Email = employee.Email;
        existingEmployee.Salary = employee.Salary;
        existingEmployee.DepartmentId = employee.DepartmentId;

        bool updated =
            await _employeeRepository.UpdateAsync(existingEmployee);

        if (!updated)
        {
            return (false, "Employee update failed");
        }

        // Queue update notification
        try
        {
            await _emailQueue.QueueEmailAsync(new EmailJob
            {
                ToEmail = recipientEmail,
                Subject = "Employee Details Updated",
                Body = $"Hello {employeeName},\n\n" +
                       "Your employee details have been updated successfully."
            });

            _logger.LogInformation(
                "Employee update notification queued for {Email}",
                recipientEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Employee {EmployeeId} was updated, but notification could not be queued.",
                employee.Id);
        }

        return (true, null);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var employee = await _employeeRepository.GetByIdAsync(id);

        if (employee == null)
        {
            return false;
        }

        return await _employeeRepository.DeleteAsync(id);
    }

    public async Task<bool> DeleteWithBackgroundEmailAsync(int id)
    {
        var employee =
            await _employeeRepository.GetByIdAsync(id);

        if (employee == null)
        {
            return false;
        }

        // Store employee details before deletion
        string employeeEmail = employee.Email;
        string employeeName = employee.Name;

        // Queue account deactivation notification
        try
        {
            await _emailQueue.QueueEmailAsync(new EmailJob
            {
                ToEmail = employeeEmail,
                Subject = "Employee Account Deactivated",
                Body = $"Hello {employeeName},\n\n" +
                       "Your employee account has been deactivated successfully."
            });

            _logger.LogInformation(
                "Account deactivation notification queued for {Email}",
                employeeEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Account deactivation notification could not be queued for Employee {EmployeeId}.",
                id);
        }

        // Delete employee from database
        return await _employeeRepository.DeleteAsync(id);
    }


    public async Task<bool> UploadProfileImageAsync(
    int employeeId,
    string imagePath)
    {
        // Check whether employee exists
        var employee = await _employeeRepository
            .GetByIdAsync(employeeId);

        if (employee == null)
        {
            return false;
        }

        // Update profile image path through repository
        return await _employeeRepository
            .UpdateProfileImageAsync(employeeId, imagePath);
    }

    public async Task<List<Employee>> GetAllCachedAsync()
    {
        const string cacheKey = "AllEmployees";

        // Step 1: Check whether employee data exists in cache
        if (_cache.TryGetValue(cacheKey, out List<Employee>? employees))
        {
            _logger.LogInformation("Employee data retrieved from cache.");

            return employees!;
        }

        // Step 2: Cache miss - retrieve employees from database
        _logger.LogInformation("Employee cache miss. Fetching from database.");

        employees = await _employeeRepository.GetAllAsync();

        // Step 3: Configure cache expiration
        var cacheOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(TimeSpan.FromMinutes(5));

        // Step 4: Store employee data in cache
        _cache.Set(cacheKey, employees, cacheOptions);

        _logger.LogInformation("Employee data stored in cache.");

        return employees;
    }
    public async Task<Employee?> GetByIdCachedAsync(int id)
    {
        return await _cacheService.GetOrCreateAsync(
            $"Employee_{id}",
            () => _employeeRepository.GetByIdAsync(id),
            TimeSpan.FromMinutes(5));
    }
}