namespace MedSync.Domain.Interfaces;

public interface IQueueNotifier
{
    Task NotifyQueueUpdatedAsync(Guid tenantId, CancellationToken ct = default);
}
