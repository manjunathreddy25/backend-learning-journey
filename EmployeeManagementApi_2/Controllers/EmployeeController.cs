using EmployeeManagementAPI.Business.Interfaces;
using EmployeeManagementAPI.DTOs;
using EmployeeManagementAPI.Models;
using Microsoft.AspNetCore.Mvc;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Hosting;
using EmployeeManagementAPI.BackgroundTasks;

namespace EmployeeManagementAPI.Controllers;

[Route("api/[controller]")]
[ApiController]
public class EmployeeController : ControllerBase
{
    private readonly IEmployeeService _employeeService;
    private readonly IWebHostEnvironment _environment;

    public EmployeeController(
    IEmployeeService employeeService,
    IWebHostEnvironment environment)
    {
        _employeeService = employeeService;
        _environment = environment;
    }

    // CREATE EMPLOYEE
    [HttpPost]
    public async Task<IActionResult> CreateEmployee(EmployeeCreateDto dto)
    {
        var employee = new Employee
        {
            Name = dto.Name,
            Email = dto.Email,
            Salary = dto.Salary,
            DepartmentId = dto.DepartmentId
        };

        var result = await _employeeService.CreateAsync(employee);

        if (result.Error != null)
            return NotFound(result.Error);

        return Ok(new
        {
            Id = result.EmployeeId,
            employee.Name,
            employee.Email,
            employee.Salary,
            employee.DepartmentId
        });
    }

    // GET ALL EMPLOYEES
    [HttpGet]
    public async Task<IActionResult> GetEmployees()
    {
        var employees = await _employeeService.GetAllAsync();

        var result = employees.Select(e => new
        {
            e.Id,
            e.Name,
            e.Email,
            e.Salary,
            DepartmentName = e.Department.Name
        });

        return Ok(result);
    }

    // GET EMPLOYEE BY ID
    [HttpGet("{id}")]
    public async Task<IActionResult> GetEmployeeById(int id)
    {
        var employee = await _employeeService.GetByIdAsync(id);

        if (employee == null)
            return NotFound("Employee not found");

        return Ok(new
        {
            employee.Id,
            employee.Name,
            employee.Email,
            employee.Salary,
            DepartmentName = employee.Department.Name
        });
    }

    // UPDATE EMPLOYEE
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateEmployee(
        int id,
        EmployeeUpdateDto dto)
    {
        var employee = new Employee
        {
            Id = id,
            Name = dto.Name,
            Email = dto.Email,
            Salary = dto.Salary,
            DepartmentId = dto.DepartmentId
        };

        var result = await _employeeService.UpdateAsync(employee);

        if (!result.Success)
        {
            if (result.Error == "Department not found")
                return NotFound(result.Error);

            if (result.Error == "Employee not found")
                return NotFound(result.Error);

            return BadRequest(result.Error);
        }

        return Ok(employee);
    }

    // DELETE EMPLOYEE
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteEmployee(int id)
    {
        bool deleted = await _employeeService.DeleteAsync(id);

        if (!deleted)
            return NotFound("Employee not found");

        return Ok("Employee deleted successfully");
    }

    // GET EMPLOYEE DETAILS WITH PROJECTS
    [HttpGet("{id}/details")]
    public async Task<IActionResult> GetEmployeeDetails(int id)
    {
        var employee = await _employeeService.GetByIdAsync(id);

        if (employee == null)
            return NotFound("Employee not found");

        var result = new
        {
            employee.Id,
            employee.Name,
            employee.Email,
            employee.Salary,
            Department = employee.Department.Name,

            Projects = employee.EmployeeProjects.Select(ep => new
            {
                ep.Project.Id,
                ep.Project.Name,
                ep.AssignedDate
            })
        };

        return Ok(result);
    }
    // global exception testing
    [HttpGet("test-exception")]
    public IActionResult TestException()
    {
        throw new Exception("Testing global exception middleware");
    }
    // Profile Images
    [HttpPost("{id}/upload-profile-image")]
    public async Task<IActionResult> UploadProfileImage(
    int id,
    IFormFile file)
    {
        // Check whether a file was selected
        if (file == null || file.Length == 0)
        {
            return BadRequest("Please select an image.");
        }

        // Maximum file size: 5 MB
        const long maxFileSize = 5 * 1024 * 1024;

        if (file.Length > maxFileSize)
        {
            return BadRequest("Image size cannot exceed 5 MB.");
        }

        // Allowed extensions
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest("Only JPG, JPEG, PNG and WebP images are allowed.");
        }

        // Allowed MIME types
        var allowedContentTypes = new[]
        {
    "image/jpeg",
    "image/png",
    "image/webp"
};

        if (!allowedContentTypes.Contains(file.ContentType.ToLowerInvariant()))
        {
            return BadRequest("Invalid image content type.");
        }
        if (!await IsValidImageAsync(file))
        {
            return BadRequest("The uploaded file is not a valid image.");
        }

        // Get the wwwroot folder path
        var webRootPath = _environment.WebRootPath;

        if (string.IsNullOrEmpty(webRootPath))
        {
            webRootPath = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot");
        }

        // Create upload directory
        var uploadFolder = Path.Combine(
            webRootPath,
            "uploads",
            "profile-images");

        Directory.CreateDirectory(uploadFolder);

        // Generate unique filename
        var fileName = $"{Guid.NewGuid()}{extension}";

        // Complete physical file path
        var filePath = Path.Combine(uploadFolder, fileName);

        // Save file
        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        // Relative URL to store in database
        var imagePath = $"/uploads/profile-images/{fileName}";

        // Update profile image path in database
        bool updated = await _employeeService.UploadProfileImageAsync(
            id,
            imagePath);

        if (!updated)
        {
            // Remove uploaded file if employee doesn't exist
            System.IO.File.Delete(filePath);

            return NotFound($"Employee with ID {id} not found.");
        }

        return Ok(new
        {
            Message = "Profile image uploaded successfully.",
            ImagePath = imagePath
        });
    }
    // secuirty 
    private static async Task<bool> IsValidImageAsync(IFormFile file)
    {
        var header = new byte[12];

        using var stream = file.OpenReadStream();

        int bytesRead = await stream.ReadAsync(header, 0, header.Length);

        if (bytesRead < 3)
            return false;

        // JPEG signature
        bool isJpeg =
            header[0] == 0xFF &&
            header[1] == 0xD8 &&
            header[2] == 0xFF;

        // PNG signature
        bool isPng =
            bytesRead >= 8 &&
            header[0] == 0x89 &&
            header[1] == 0x50 &&
            header[2] == 0x4E &&
            header[3] == 0x47 &&
            header[4] == 0x0D &&
            header[5] == 0x0A &&
            header[6] == 0x1A &&
            header[7] == 0x0A;

        // WebP signature: RIFF....WEBP
        bool isWebP =
            bytesRead >= 12 &&
            header[0] == 'R' &&
            header[1] == 'I' &&
            header[2] == 'F' &&
            header[3] == 'F' &&
            header[8] == 'W' &&
            header[9] == 'E' &&
            header[10] == 'B' &&
            header[11] == 'P';

        return isJpeg || isPng || isWebP;
    }



    /// <summary>
    /// Creates a new employee and queues a welcome email
    /// for background processing.
    /// </summary>
    /// <param name="dto">Employee creation details.</param>
    /// <returns>Created employee details.</returns>
    [HttpPost("background-email")]
    public async Task<IActionResult> CreateEmployeeWithBackgroundEmail(
        EmployeeCreateDto dto)
    {
        var employee = new Employee
        {
            Name = dto.Name,
            Email = dto.Email,
            Salary = dto.Salary,
            DepartmentId = dto.DepartmentId
        };

        var result =
            await _employeeService.CreateWithBackgroundEmailAsync(employee);

        if (result.Error != null)
            return NotFound(result.Error);

        return Ok(new
        {
            Id = result.EmployeeId,
            employee.Name,
            employee.Email,
            employee.Salary,
            employee.DepartmentId,
            Message = "Employee created and welcome email queued successfully."
        });
    }

    /// <summary>
    /// Updates employee details and queues an update notification
    /// for background processing.
    /// </summary>
    /// <param name="id">Employee ID.</param>
    /// <param name="dto">Updated employee details.</param>
    /// <returns>Updated employee details.</returns>
    [HttpPut("background-email-update/{id}")]
    public async Task<IActionResult> UpdateEmployeeWithBackgroundEmail(
        int id,
        EmployeeUpdateDto dto)
    {
        var employee = new Employee
        {
            Id = id,
            Name = dto.Name,
            Email = dto.Email,
            Salary = dto.Salary,
            DepartmentId = dto.DepartmentId
        };

        var result =
            await _employeeService.UpdateWithBackgroundEmailAsync(employee);

        if (!result.Success)
        {
            if (result.Error == "Department not found" ||
                result.Error == "Employee not found")
            {
                return NotFound(result.Error);
            }

            return BadRequest(result.Error);
        }

        return Ok(new
        {
            employee.Id,
            employee.Name,
            employee.Email,
            employee.Salary,
            employee.DepartmentId,
            Message = "Employee updated and notification queued successfully."
        });
    }

    /// <summary>
    /// Deletes an employee and queues an account deactivation
    /// notification for background processing.
    /// </summary>
    /// <param name="id">Employee ID.</param>
    /// <returns>Deletion result.</returns>
    [HttpDelete("background-email-delete/{id}")]
    public async Task<IActionResult> DeleteEmployeeWithBackgroundEmail(int id)
    {
        bool deleted =
            await _employeeService.DeleteWithBackgroundEmailAsync(id);

        if (!deleted)
            return NotFound("Employee not found or deletion failed.");

        return Ok(
            "Employee deleted and deactivation notification queued successfully.");
    }

    /// <summary>
    /// Retrieves all employees using in-memory caching.
    /// </summary>
    /// <returns>Employee records from cache or database.</returns>
    [HttpGet("cached")]
    public async Task<IActionResult> GetEmployeesCached()
    {
        var employees = await _employeeService.GetAllCachedAsync();

        return Ok(employees);
    }
    /// <summary>
    /// Cache retrieval by ID 
    /// </summary>
    [HttpGet("cached/{id}")]
    public async Task<IActionResult> GetEmployeeByIdCached(int id)
    {
        var employee = await _employeeService.GetByIdCachedAsync(id);

        if (employee == null)
            return NotFound("Employee not found");

        return Ok(new
        {
            employee.Id,
            employee.Name,
            employee.Email,
            employee.Salary,
            DepartmentName = employee.Department?.Name
        });
    }
}