namespace MedSync.Contracts.Slots;

public record CreateSlotRequest(
    Guid DoctorId,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime);
