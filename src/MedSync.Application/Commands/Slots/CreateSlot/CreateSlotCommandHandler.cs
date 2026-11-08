using MediatR;
using MedSync.Contracts.Slots;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Commands.Slots.CreateSlot;

public class CreateSlotCommandHandler : IRequestHandler<CreateSlotCommand, SlotResponse>
{
    private readonly IRepository<Slot> _slotRepo;
    private readonly IRepository<Doctor> _doctorRepo;
    private readonly IUnitOfWork _uow;
    private readonly ITenantService _tenantService;
    private readonly ICacheService _cache;

    public CreateSlotCommandHandler(
        IRepository<Slot> slotRepo,
        IRepository<Doctor> doctorRepo,
        IUnitOfWork uow,
        ITenantService tenantService,
        ICacheService cache)
    {
        _slotRepo = slotRepo;
        _doctorRepo = doctorRepo;
        _uow = uow;
        _tenantService = tenantService;
        _cache = cache;
    }

    public async Task<SlotResponse> Handle(CreateSlotCommand cmd, CancellationToken ct)
    {
        var doctor = await _doctorRepo.GetByIdAsync(cmd.DoctorId, ct)
            ?? throw new KeyNotFoundException($"Doctor {cmd.DoctorId} not found.");

        var slot = new Slot
        {
            TenantId = _tenantService.TenantId,
            DoctorId = doctor.Id,
            StartTime = cmd.StartTime,
            EndTime = cmd.EndTime,
            IsAvailable = true
        };

        await _slotRepo.AddAsync(slot, ct);
        await _uow.SaveChangesAsync(ct);

        await _cache.RemoveAsync(CacheKeys.AvailableSlots(_tenantService.TenantId), ct);

        return ToResponse(slot);
    }

    internal static SlotResponse ToResponse(Slot s) =>
        new(s.Id, s.DoctorId, s.StartTime, s.EndTime, s.IsAvailable);
}
