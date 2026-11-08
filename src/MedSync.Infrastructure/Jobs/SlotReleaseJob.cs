using MedSync.Application;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace MedSync.Infrastructure.Jobs;

public class SlotReleaseJob
{
    private readonly IRepository<Slot> _slotRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICacheService _cache;
    private readonly ILogger<SlotReleaseJob> _logger;

    public SlotReleaseJob(
        IRepository<Slot> slotRepo,
        IUnitOfWork uow,
        ICacheService cache,
        ILogger<SlotReleaseJob> logger)
    {
        _slotRepo = slotRepo;
        _uow = uow;
        _cache = cache;
        _logger = logger;
    }

    public async Task RunAsync()
    {
        var now = DateTimeOffset.UtcNow;

        var expiredSlots = await _slotRepo.FindAsync(
            s => !s.IsAvailable && s.HeldUntil != null && s.HeldUntil < now);

        if (!expiredSlots.Any()) return;

        var affectedTenants = new HashSet<Guid>();

        foreach (var slot in expiredSlots)
        {
            slot.IsAvailable = true;
            slot.HeldUntil = null;
            _slotRepo.Update(slot);
            affectedTenants.Add(slot.TenantId);
        }

        await _uow.SaveChangesAsync();

        foreach (var tenantId in affectedTenants)
            await _cache.RemoveAsync(CacheKeys.AvailableSlots(tenantId));

        _logger.LogInformation("SlotReleaseJob: released {Count} expired slots.", expiredSlots.Count);
    }
}
