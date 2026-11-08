using MedSync.Api.Hubs;
using MedSync.Domain.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace MedSync.Api.Services;

public class SignalRQueueNotifier : IQueueNotifier
{
    private readonly IHubContext<QueueStatusHub> _hubContext;

    public SignalRQueueNotifier(IHubContext<QueueStatusHub> hubContext)
        => _hubContext = hubContext;

    public Task NotifyQueueUpdatedAsync(Guid tenantId, CancellationToken ct = default)
        => _hubContext.Clients
            .Group($"tenant-{tenantId}")
            .SendAsync("QueueUpdated", cancellationToken: ct);
}
