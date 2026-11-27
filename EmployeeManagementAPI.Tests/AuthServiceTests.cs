
using EmployeeManagementAPI.Data;
using EmployeeManagementAPI.DTOs;
using EmployeeManagementAPI.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EmployeeManagementAPI.Tests;

public class AuthServiceTests
{
    [Fact]
    public async Task RegisterAsync_WithValidDetails_ReturnsSuccess()
    {
        // ARRANGE

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        var authService = new AuthService(context);

        var request = new RegisterRequest
        {
            Username = "Manjunath",
            Email = "manjunath@gmail.com",
            Password = "Password123"
        };

        // ACT

        var result = await authService.RegisterAsync(request);

        // ASSERT

        Assert.True(result.Success);

        Assert.Equal("Registration successful.", result.Message);

        var savedUser = await context.Users
            .SingleOrDefaultAsync(u => u.Email == "manjunath@gmail.com");

        Assert.NotNull(savedUser);

        Assert.NotEqual("Password123", savedUser.PasswordHash);
    }

    [Fact]
    public async Task RegisterAsync_WithDuplicateEmail_ReturnsFailure()
    {
        // ARRANGE

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        // Insert an existing user
        context.Users.Add(new User
        {
            Username = "Rahul",
            Email = "rahul@gmail.com",
            PasswordHash = "ExistingHashedPassword",
            Role = "Employee"
        });

        await context.SaveChangesAsync();

        var authService = new AuthService(context);

        var request = new RegisterRequest
        {
            Username = "Arun",
            Email = "rahul@gmail.com",
            Password = "Password123"
        };

        // ACT

        var result = await authService.RegisterAsync(request);

        // ASSERT

        Assert.False(result.Success);

        Assert.Equal(
            "Email or username is already registered.",
            result.Message);

        Assert.Equal(1, await context.Users.CountAsync());
    }

}
