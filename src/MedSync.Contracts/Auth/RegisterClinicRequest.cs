namespace MedSync.Contracts.Auth;

public record RegisterClinicRequest(
    string ClinicName,
    string ClinicEmail,
    string ClinicPhone,
    string AdminFirstName,
    string AdminLastName,
    string AdminEmail,
    string AdminPassword
);
