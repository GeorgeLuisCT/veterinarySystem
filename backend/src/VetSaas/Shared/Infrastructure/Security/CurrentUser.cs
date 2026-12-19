using System.Security.Claims;
using VetSaas.Shared.Application;

namespace VetSaas.Shared.Infrastructure.Security;

/// <summary>Usuario de la petición, leído del JWT (equivale a JwtTokenProvider del backend anterior).</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
    Guid? EmployeeId { get; }
    /// <summary>Sucursal elegida en la sesión; null si aún no eligió (o trabaja sobre todas).</summary>
    Guid? BranchId { get; }
    /// <summary>Correo del usuario de la sesión.</summary>
    string? Email { get; }
    IReadOnlyCollection<string> Roles { get; }
    IReadOnlySet<string> Permissions { get; }
    bool HasPermission(string permission);
    /// <summary>Correo del superadmin si es una sesión de soporte (impersonación); null si no.</summary>
    string? ImpersonatedBy { get; }
    /// <summary>Id del usuario; 401 si la petición no trae sesión.</summary>
    Guid RequireUserId();
    Guid RequireEmployeeId();
}

public sealed class CurrentUser : ICurrentUser
{
    private readonly ClaimsPrincipal? _principal;

    public CurrentUser(IHttpContextAccessor accessor) => _principal = accessor.HttpContext?.User;

    public bool IsAuthenticated => _principal?.Identity?.IsAuthenticated == true;
    public Guid? UserId => GuidClaim(AppClaims.UserId);
    public Guid? EmployeeId => GuidClaim(AppClaims.EmployeeId);
    public Guid? BranchId => GuidClaim(AppClaims.BranchId);
    public string? Email => _principal?.FindFirstValue(AppClaims.Email);

    public IReadOnlyCollection<string> Roles =>
        _principal?.FindAll(AppClaims.Roles).Select(claim => claim.Value).ToList() ?? new List<string>();

    public IReadOnlySet<string> Permissions => _principal.Permissions();
    public bool HasPermission(string permission) => _principal.HasPermission(permission);
    public string? ImpersonatedBy => _principal?.FindFirstValue(AppClaims.ImpersonatedBy);

    public Guid RequireUserId() => UserId ?? throw new UnauthorizedException();
    public Guid RequireEmployeeId() => EmployeeId ?? throw new UnauthorizedException();

    private Guid? GuidClaim(string claim) =>
        Guid.TryParse(_principal?.FindFirstValue(claim), out Guid value) ? value : null;
}
