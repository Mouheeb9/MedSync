namespace MedSync.Domain.Events;

public record AppointmentCancelledEvent(
    Guid AppointmentId,
    Guid SlotId,
    Guid TenantId,
    DateTimeOffset CancelledAt);
