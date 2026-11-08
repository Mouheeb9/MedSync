namespace MedSync.Contracts.Appointments;

public record AppointmentResponse(
    Guid Id,
    Guid PatientId,
    Guid DoctorId,
    Guid SlotId,
    string Status,
    DateTimeOffset BookedAt,
    DateTimeOffset? CancelledAt);
