namespace MedSync.Domain.Common;

public abstract class SoftDeletableEntity : TenantScopedEntity
{
    public DateTimeOffset? DeletedAt { get; set; }
    public bool IsDeleted => DeletedAt.HasValue;
}
