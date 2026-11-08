using MedSync.Domain.Common;

namespace MedSync.Domain.Entities;

public class Patient : SoftDeletableEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public DateOnly? DateOfBirth { get; set; }

    public Clinic Clinic { get; set; } = null!;
    public ICollection<Appointment> Appointments { get; set; } = [];
}
