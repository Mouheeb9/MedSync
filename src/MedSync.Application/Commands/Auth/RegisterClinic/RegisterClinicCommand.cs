using MediatR;
using MedSync.Contracts.Auth;

namespace MedSync.Application.Commands.Auth.RegisterClinic;

public record RegisterClinicCommand(
    string ClinicName,
    string ClinicEmail,
    string ClinicPhone,
    string AdminFirstName,
    string AdminLastName,
    string AdminEmail,
    string AdminPassword
) : IRequest<AuthResponse>;
