namespace MedSync.Contracts.Auth;

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiry,
    Guid TenantId,
    Guid UserId,
    string Role
);
