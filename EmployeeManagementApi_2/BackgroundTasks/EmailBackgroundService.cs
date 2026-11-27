
using EmployeeManagementAPI.Business.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeManagementAPI.BackgroundTasks;

public class EmailBackgroundService : BackgroundService
{
    private readonly EmailQueue _emailQueue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailBackgroundService> _logger;

    public EmailBackgroundService(
        EmailQueue emailQueue,
        IServiceScopeFactory scopeFactory,
        ILogger<EmailBackgroundService> logger)
    {
        _emailQueue = emailQueue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation("Email Background Service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var job = await _emailQueue.DequeueEmailAsync(
                    stoppingToken);

                using var scope = _scopeFactory.CreateScope();

                var emailService = scope.ServiceProvider
                    .GetRequiredService<IEmailService>();

                await emailService.SendEmailAsync(
                    job.ToEmail,
                    job.Subject,
                    job.Body);

                _logger.LogInformation(
                    "Background email sent to {Email}",
                    job.ToEmail);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to process a background email job.");
            }
        }

        _logger.LogInformation("Email Background Service stopped.");
    }
}
