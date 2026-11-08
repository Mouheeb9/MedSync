using MediatR;
using MedSync.Contracts.Auth;

namespace MedSync.Application.Commands.Auth.RefreshTokens;

public record RefreshTokenCommand(string RefreshToken) : IRequest<AuthResponse>;
