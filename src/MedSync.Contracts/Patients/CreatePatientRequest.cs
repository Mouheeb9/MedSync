namespace MedSync.Contracts.Patients;

public record CreatePatientRequest(
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    DateOnly? DateOfBirth);
