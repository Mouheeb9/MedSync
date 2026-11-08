using MedSync.Domain.Interfaces;

namespace MedSync.Infrastructure.Services;

public class NullQueueNotifier : IQueueNotifier
{
    public Task NotifyQueueUpdatedAsync(Guid tenantId, CancellationToken ct = default)
        => Task.CompletedTask;
}
