using System.Security.Claims;
using MedSync.Domain.Interfaces;
using Microsoft.AspNetCore.Http;

namespace MedSync.Infrastructure.Services;

public class TenantService : ITenantService
{
    public Guid TenantId { get; }
    public Guid UserId { get; }
    public string UserRole { get; }

    public TenantService(IHttpContextAccessor httpContextAccessor)
    {
        var claims = httpContextAccessor.HttpContext?.User.Claims;
        TenantId = Guid.TryParse(claims?.FirstOrDefault(c => c.Type == "tenantId")?.Value, out var tid) ? tid : Guid.Empty;
        UserId = Guid.TryParse(claims?.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : Guid.Empty;
        UserRole = claims?.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value ?? string.Empty;
    }
}
