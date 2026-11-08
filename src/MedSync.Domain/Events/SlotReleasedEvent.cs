namespace MedSync.Domain.Events;

public record SlotReleasedEvent(
    Guid SlotId,
    Guid DoctorId,
    Guid TenantId);
