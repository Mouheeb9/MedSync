using MedSync.Domain.Common;

namespace MedSync.Domain.Entities;

public class AuditLog : TenantScopedEntity
{
    public string Entity { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public Guid ActorId { get; set; }
    public string? Payload { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}
