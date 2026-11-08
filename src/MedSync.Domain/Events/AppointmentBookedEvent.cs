namespace MedSync.Domain.Events;

public record AppointmentBookedEvent(
    Guid AppointmentId,
    Guid PatientId,
    Guid DoctorId,
    Guid SlotId,
    Guid TenantId,
    DateTimeOffset BookedAt,
    DateTimeOffset SlotStartTime);
