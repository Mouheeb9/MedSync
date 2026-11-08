using MediatR;
using MedSync.Contracts.Auth;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Commands.Auth.RefreshTokens;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, AuthResponse>
{
    private readonly IRepository<RefreshToken> _refreshTokenRepo;
    private readonly IRepository<User> _userRepo;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _uow;

    public RefreshTokenCommandHandler(
        IRepository<RefreshToken> refreshTokenRepo,
        IRepository<User> userRepo,
        ITokenService tokenService,
        IUnitOfWork uow)
    {
        _refreshTokenRepo = refreshTokenRepo;
        _userRepo = userRepo;
        _tokenService = tokenService;
        _uow = uow;
    }

    public async Task<AuthResponse> Handle(RefreshTokenCommand cmd, CancellationToken ct)
    {
        var tokens = await _refreshTokenRepo.FindAsync(
            t => t.Token == cmd.RefreshToken && !t.IsRevoked, ct);

        var existing = tokens.FirstOrDefault()
            ?? throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        if (existing.ExpiresAt < DateTimeOffset.UtcNow)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var users = await _userRepo.FindAsync(u => u.Id == existing.UserId && u.IsActive, ct);
        var user = users.FirstOrDefault()
            ?? throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        existing.IsRevoked = true;
        existing.RevokedAt = DateTimeOffset.UtcNow;
        _refreshTokenRepo.Update(existing);

        var rawRefresh = _tokenService.GenerateRefreshToken();
        await _refreshTokenRepo.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            Token = rawRefresh,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
        }, ct);

        await _uow.SaveChangesAsync(ct);

        var accessToken = _tokenService.GenerateAccessToken(user);
        var expiry = DateTimeOffset.UtcNow.AddMinutes(60);

        return new AuthResponse(accessToken, rawRefresh, expiry, user.TenantId, user.Id, user.Role);
    }
}
