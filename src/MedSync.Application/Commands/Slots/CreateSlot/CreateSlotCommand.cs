using MediatR;
using MedSync.Contracts.Slots;

namespace MedSync.Application.Commands.Slots.CreateSlot;

public record CreateSlotCommand(
    Guid DoctorId,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime) : IRequest<SlotResponse>;
