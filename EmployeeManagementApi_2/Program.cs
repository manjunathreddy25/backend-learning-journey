using EmployeeManagementAPI.Business;
using EmployeeManagementAPI.Business.Interfaces;
using EmployeeManagementAPI.Data;
using EmployeeManagementAPI.Middleware;
using EmployeeManagementAPI.Repository;
using EmployeeManagementAPI.Repository.Interfaces;
using EmployeeManagementAPI.Validators;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.EntityFrameworkCore;
using Serilog;
using EmployeeManagementAPI.Configurations;
using Microsoft.Extensions.Options;
using EmployeeManagementAPI.BackgroundTasks;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);
// Email
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));
// Caching
builder.Services.AddMemoryCache();
// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File(
        "Logs/log-.txt",
        rollingInterval: RollingInterval.Day)
    .CreateLogger();

// Use Serilog
builder.Host.UseSerilog();
// Repository Registration
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
// Employee Service 
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
// Email Service - Direct Gmail SMTP
builder.Services.AddScoped<IEmailService, EmailService>();

// Background Email Queue
builder.Services.AddSingleton<EmailQueue>();

// Background Worker
builder.Services.AddHostedService<EmailBackgroundService>();
// Cache registration 
builder.Services.AddScoped<ICacheService, CacheService>();
// Add services to the container.

// Controllers
builder.Services.AddControllers();

// FluentValidation automatic MVC validation
builder.Services.AddFluentValidationAutoValidation();

// Register validators
builder.Services.AddValidatorsFromAssemblyContaining<EmployeeCreateDtoValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<EmployeeUpdateDtoValidator>();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";

    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);

    options.IncludeXmlComments(xmlPath);
});

// DB Context
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        ServerVersion.AutoDetect(
            builder.Configuration.GetConnectionString("DefaultConnection")
        )
    )
);
var app = builder.Build();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseMiddleware<GlobalExceptionMiddleware>();
// files
app.UseStaticFiles();
app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
