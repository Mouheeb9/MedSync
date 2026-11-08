namespace MedSync.Contracts.Doctors;

public record DoctorResponse(
    Guid Id,
    string FirstName,
    string LastName,
    string Specialization,
    string Email,
    string Phone);
