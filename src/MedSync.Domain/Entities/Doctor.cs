using MedSync.Domain.Common;

namespace MedSync.Domain.Entities;

public class Doctor : SoftDeletableEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;

    public Clinic Clinic { get; set; } = null!;
    public ICollection<Slot> Slots { get; set; } = [];
    public ICollection<Appointment> Appointments { get; set; } = [];
}
