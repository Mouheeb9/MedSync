namespace MedSync.Contracts.Doctors;

public record CreateDoctorRequest(
    string FirstName,
    string LastName,
    string Specialization,
    string Email,
    string Phone);
