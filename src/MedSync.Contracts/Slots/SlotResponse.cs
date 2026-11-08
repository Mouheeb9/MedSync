namespace MedSync.Contracts.Slots;

public record SlotResponse(
    Guid Id,
    Guid DoctorId,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    bool IsAvailable);
