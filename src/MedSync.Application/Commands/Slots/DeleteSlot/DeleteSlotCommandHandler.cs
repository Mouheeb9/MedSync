using MediatR;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Commands.Slots.DeleteSlot;

public class DeleteSlotCommandHandler : IRequestHandler<DeleteSlotCommand>
{
    private readonly IRepository<Slot> _slotRepo;
    private readonly IUnitOfWork _uow;
    private readonly ITenantService _tenantService;
    private readonly ICacheService _cache;

    public DeleteSlotCommandHandler(
        IRepository<Slot> slotRepo,
        IUnitOfWork uow,
        ITenantService tenantService,
        ICacheService cache)
    {
        _slotRepo = slotRepo;
        _uow = uow;
        _tenantService = tenantService;
        _cache = cache;
    }

    public async Task Handle(DeleteSlotCommand cmd, CancellationToken ct)
    {
        var slot = await _slotRepo.GetByIdAsync(cmd.Id, ct)
            ?? throw new KeyNotFoundException($"Slot {cmd.Id} not found.");

        if (!slot.IsAvailable)
            throw new InvalidOperationException("Cannot delete a slot that is already booked.");

        _slotRepo.Remove(slot);
        await _uow.SaveChangesAsync(ct);

        await _cache.RemoveAsync(CacheKeys.AvailableSlots(_tenantService.TenantId), ct);
    }
}
