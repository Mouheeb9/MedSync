namespace MedSync.Domain.Interfaces;

public interface INotificationService
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
    Task SendSmsAsync(string to, string message, CancellationToken ct = default);
}
