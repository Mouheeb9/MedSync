using MedSync.Domain.Common;

namespace MedSync.Domain.Entities;

public class User : TenantScopedEntity
{
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public Clinic Clinic { get; set; } = null!;
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
}
