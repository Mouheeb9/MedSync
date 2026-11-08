using MedSync.Domain.Common;

namespace MedSync.Domain.Entities;

public class Clinic : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<User> Users { get; set; } = [];
    public ICollection<Doctor> Doctors { get; set; } = [];
    public ICollection<Patient> Patients { get; set; } = [];
    public ICollection<Slot> Slots { get; set; } = [];
}
