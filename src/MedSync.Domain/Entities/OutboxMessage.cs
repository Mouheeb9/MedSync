using MedSync.Domain.Common;
using MedSync.Domain.Enums;

namespace MedSync.Domain.Entities;

public class OutboxMessage : TenantScopedEntity
{
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public OutboxMessageStatus Status { get; set; } = OutboxMessageStatus.Pending;
    public DateTimeOffset? ProcessedAt { get; set; }
    public int RetryCount { get; set; }
    public string? Error { get; set; }
}
