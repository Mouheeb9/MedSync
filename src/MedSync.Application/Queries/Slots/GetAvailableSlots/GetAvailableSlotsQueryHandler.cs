using MediatR;
using MedSync.Application.Commands.Slots.CreateSlot;
using MedSync.Contracts.Slots;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Queries.Slots.GetAvailableSlots;

public class GetAvailableSlotsQueryHandler : IRequestHandler<GetAvailableSlotsQuery, IReadOnlyList<SlotResponse>>
{
    private readonly IRepository<Slot> _slotRepo;
    private readonly ICacheService _cache;
    private readonly ITenantService _tenantService;

    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(2);

    public GetAvailableSlotsQueryHandler(
        IRepository<Slot> slotRepo,
        ICacheService cache,
        ITenantService tenantService)
    {
        _slotRepo = slotRepo;
        _cache = cache;
        _tenantService = tenantService;
    }

    public async Task<IReadOnlyList<SlotResponse>> Handle(GetAvailableSlotsQuery query, CancellationToken ct)
    {
        var cacheKey = CacheKeys.AvailableSlots(_tenantService.TenantId);

        var cached = await _cache.GetAsync<List<SlotResponse>>(cacheKey, ct);
        if (cached is not null)
            return Filter(cached, query);

        var now = DateTimeOffset.UtcNow;
        var slots = await _slotRepo.FindAsync(
            s => s.IsAvailable && (s.HeldUntil == null || s.HeldUntil < now), ct);

        var responses = slots.Select(CreateSlotCommandHandler.ToResponse).ToList();

        await _cache.SetAsync(cacheKey, responses, CacheTtl, ct);

        return Filter(responses, query);
    }

    private static IReadOnlyList<SlotResponse> Filter(IEnumerable<SlotResponse> slots, GetAvailableSlotsQuery query)
    {
        var result = slots.AsEnumerable();

        if (query.DoctorId.HasValue)
            result = result.Where(s => s.DoctorId == query.DoctorId.Value);

        if (query.Date.HasValue)
            result = result.Where(s => DateOnly.FromDateTime(s.StartTime.LocalDateTime) == query.Date.Value);

        return result.ToList();
    }
}
