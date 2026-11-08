using MedSync.Domain.Common;

namespace MedSync.Domain.Entities;

public class WaitlistEntry : TenantScopedEntity
{
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid? AppointmentId { get; set; }
    public int Position { get; set; }
    public bool IsPromoted { get; set; }
    public DateTimeOffset? PromotedAt { get; set; }

    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Appointment? Appointment { get; set; }
}
