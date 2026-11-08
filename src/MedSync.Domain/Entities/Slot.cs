using MedSync.Domain.Common;

namespace MedSync.Domain.Entities;

public class Slot : TenantScopedEntity
{
    public Guid DoctorId { get; set; }
    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset EndTime { get; set; }
    public bool IsAvailable { get; set; } = true;
    public DateTimeOffset? HeldUntil { get; set; }

    public Doctor Doctor { get; set; } = null!;
    public Clinic Clinic { get; set; } = null!;
    public Appointment? Appointment { get; set; }
}
