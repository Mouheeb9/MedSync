using MediatR;
using MedSync.Contracts.Doctors;

namespace MedSync.Application.Commands.Doctors.CreateDoctor;

public record CreateDoctorCommand(
    string FirstName,
    string LastName,
    string Specialization,
    string Email,
    string Phone) : IRequest<DoctorResponse>;
