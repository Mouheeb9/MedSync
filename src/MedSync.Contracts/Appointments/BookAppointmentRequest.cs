namespace MedSync.Contracts.Appointments;

public record BookAppointmentRequest(
    Guid PatientId,
    Guid DoctorId,
    Guid SlotId);
