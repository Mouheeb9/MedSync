using MediatR;
using MedSync.Contracts.Auth;

namespace MedSync.Application.Commands.Auth.Login;

public record LoginCommand(string Email, string Password) : IRequest<AuthResponse>;
