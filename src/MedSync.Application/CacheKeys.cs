namespace MedSync.Application;

public static class CacheKeys
{
    public static string AvailableSlots(Guid tenantId) => $"slots:available:{tenantId}";
}
