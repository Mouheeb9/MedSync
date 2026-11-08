namespace MedSync.Domain.Interfaces;

public interface ITenantService
{
    Guid TenantId { get; }
    Guid UserId { get; }
    string UserRole { get; }
}
