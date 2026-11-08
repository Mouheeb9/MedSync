using MediatR;
using MedSync.Contracts.Slots;

namespace MedSync.Application.Queries.Slots.GetAvailableSlots;

public record GetAvailableSlotsQuery(Guid? DoctorId, DateOnly? Date) : IRequest<IReadOnlyList<SlotResponse>>;
