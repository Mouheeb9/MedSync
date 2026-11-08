using MediatR;
using MedSync.Contracts.Patients;

namespace MedSync.Application.Commands.Patients.CreatePatient;

public record CreatePatientCommand(
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    DateOnly? DateOfBirth) : IRequest<PatientResponse>;
