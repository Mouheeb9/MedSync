using MediatR;

namespace MedSync.Application.Commands.Slots.DeleteSlot;

public record DeleteSlotCommand(Guid Id) : IRequest;
