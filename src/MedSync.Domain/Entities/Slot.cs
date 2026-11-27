using MedSync.Domain.Common;

namespace MedSync.Domain.Entities;

public class Slot : TenantScopedEntity
{
    public Guid DoctorId { get; set; }
    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset EndTime { get; set; }
    public bool IsAvailable { get; set; } = true;
    public DateTimeOffset? HeldUntil { get; set; }

    // Concurrency token (mapped to Postgres xmin). Two requests that load the same slot
    // and both try to claim it: the second save fails instead of silently overwriting.
    public uint Version { get; set; }

    public Doctor Doctor { get; set; } = null!;
    public Clinic Clinic { get; set; } = null!;

    // A slot keeps its appointment history: cancelled (soft-deleted) appointments stay,
    // and at most one active appointment is enforced by a filtered unique index.
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
