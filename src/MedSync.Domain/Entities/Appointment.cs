using MedSync.Domain.Common;
using MedSync.Domain.Enums;

namespace MedSync.Domain.Entities;

public class Appointment : SoftDeletableEntity
{
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid SlotId { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public DateTimeOffset BookedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CancelledAt { get; set; }

    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Slot Slot { get; set; } = null!;
    public WaitlistEntry? WaitlistEntry { get; set; }
}
