using MediatR;
using MedSync.Contracts.Auth;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Commands.Auth.RegisterClinic;

public class RegisterClinicCommandHandler : IRequestHandler<RegisterClinicCommand, AuthResponse>
{
    private readonly IUnitOfWork _uow;
    private readonly IRepository<Clinic> _clinicRepo;
    private readonly IRepository<User> _userRepo;
    private readonly IRepository<RefreshToken> _refreshTokenRepo;
    private readonly ITokenService _tokenService;
    private readonly IPasswordHasher _passwordHasher;

    public RegisterClinicCommandHandler(
        IUnitOfWork uow,
        IRepository<Clinic> clinicRepo,
        IRepository<User> userRepo,
        IRepository<RefreshToken> refreshTokenRepo,
        ITokenService tokenService,
        IPasswordHasher passwordHasher)
    {
        _uow = uow;
        _clinicRepo = clinicRepo;
        _userRepo = userRepo;
        _refreshTokenRepo = refreshTokenRepo;
        _tokenService = tokenService;
        _passwordHasher = passwordHasher;
    }

    public async Task<AuthResponse> Handle(RegisterClinicCommand cmd, CancellationToken ct)
    {
        var existing = await _userRepo.FindAsync(u => u.Email == cmd.AdminEmail, ct);
        if (existing.Any())
            throw new InvalidOperationException("An account with this email already exists.");

        var clinic = new Clinic
        {
            Name = cmd.ClinicName,
            Email = cmd.ClinicEmail,
            Phone = cmd.ClinicPhone
        };
        await _clinicRepo.AddAsync(clinic, ct);

        var user = new User
        {
            TenantId = clinic.Id,
            Email = cmd.AdminEmail,
            PasswordHash = _passwordHasher.Hash(cmd.AdminPassword),
            FirstName = cmd.AdminFirstName,
            LastName = cmd.AdminLastName,
            Role = "Admin",
            IsActive = true
        };
        await _userRepo.AddAsync(user, ct);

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

        return new AuthResponse(accessToken, rawRefresh, expiry, clinic.Id, user.Id, user.Role);
    }
}
