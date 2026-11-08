using MediatR;
using MedSync.Contracts.Auth;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Commands.Auth.Login;

public class LoginCommandHandler : IRequestHandler<LoginCommand, AuthResponse>
{
    private readonly IRepository<User> _userRepo;
    private readonly IRepository<RefreshToken> _refreshTokenRepo;
    private readonly ITokenService _tokenService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _uow;

    public LoginCommandHandler(
        IRepository<User> userRepo,
        IRepository<RefreshToken> refreshTokenRepo,
        ITokenService tokenService,
        IPasswordHasher passwordHasher,
        IUnitOfWork uow)
    {
        _userRepo = userRepo;
        _refreshTokenRepo = refreshTokenRepo;
        _tokenService = tokenService;
        _passwordHasher = passwordHasher;
        _uow = uow;
    }

    public async Task<AuthResponse> Handle(LoginCommand cmd, CancellationToken ct)
    {
        var users = await _userRepo.FindAsync(u => u.Email == cmd.Email && u.IsActive, ct);
        var user = users.FirstOrDefault()
            ?? throw new UnauthorizedAccessException("Invalid credentials.");

        if (!_passwordHasher.Verify(cmd.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials.");

        var rawRefresh = _tokenService.GenerateRefreshToken();
        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            Token = rawRefresh,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
        };
        await _refreshTokenRepo.AddAsync(refreshToken, ct);
        await _uow.SaveChangesAsync(ct);

        var accessToken = _tokenService.GenerateAccessToken(user);
        var expiry = DateTimeOffset.UtcNow.AddMinutes(60);

        return new AuthResponse(accessToken, rawRefresh, expiry, user.TenantId, user.Id, user.Role);
    }
}
