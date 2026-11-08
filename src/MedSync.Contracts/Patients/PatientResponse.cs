namespace MedSync.Contracts.Patients;

public record PatientResponse(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    DateOnly? DateOfBirth);
