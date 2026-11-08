using MedSync.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace MedSync.Infrastructure.Services;

public class ConsoleNotificationService : INotificationService
{
    private readonly ILogger<ConsoleNotificationService> _logger;

    public ConsoleNotificationService(ILogger<ConsoleNotificationService> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        _logger.LogInformation("[EMAIL STUB] To: {To} | Subject: {Subject} | Body: {Body}", to, subject, body);
        return Task.CompletedTask;
    }

    public Task SendSmsAsync(string to, string message, CancellationToken ct = default)
    {
        _logger.LogInformation("[SMS STUB] To: {To} | Message: {Message}", to, message);
        return Task.CompletedTask;
    }
}
