using System.Security.Claims;
using VetSaas.Shared.Application;

namespace VetSaas.Shared.Infrastructure.Security;

/// <summary>Usuario de la petición, leído del JWT (equivale a JwtTokenProvider del backend anterior).</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    long? UserId { get; }
    long? EmployeeId { get; }
    /// <summary>Sucursal elegida en la sesión; null si aún no eligió (o trabaja sobre todas).</summary>
    long? BranchId { get; }
    /// <summary>Correo del usuario de la sesión.</summary>
    string? Email { get; }
    IReadOnlyCollection<string> Roles { get; }
    IReadOnlySet<string> Permissions { get; }
    bool HasPermission(string permission);
    /// <summary>Correo del superadmin si es una sesión de soporte (impersonación); null si no.</summary>
    string? ImpersonatedBy { get; }
    /// <summary>Id del usuario; 401 si la petición no trae sesión.</summary>
    long RequireUserId();
    long RequireEmployeeId();
}

public sealed class CurrentUser : ICurrentUser
{
    private readonly ClaimsPrincipal? _principal;

    public CurrentUser(IHttpContextAccessor accessor) => _principal = accessor.HttpContext?.User;

    public bool IsAuthenticated => _principal?.Identity?.IsAuthenticated == true;
    public long? UserId => Long(AppClaims.UserId);
    public long? EmployeeId => Long(AppClaims.EmployeeId);
    public long? BranchId => Long(AppClaims.BranchId);
    public string? Email => _principal?.FindFirstValue(AppClaims.Email);

    public IReadOnlyCollection<string> Roles =>
        _principal?.FindAll(AppClaims.Roles).Select(claim => claim.Value).ToList() ?? new List<string>();

    public IReadOnlySet<string> Permissions => _principal.Permissions();
    public bool HasPermission(string permission) => _principal.HasPermission(permission);
    public string? ImpersonatedBy => _principal?.FindFirstValue(AppClaims.ImpersonatedBy);

    public long RequireUserId() => UserId ?? throw new UnauthorizedException();
    public long RequireEmployeeId() => EmployeeId ?? throw new UnauthorizedException();

    private long? Long(string claim) =>
        long.TryParse(_principal?.FindFirstValue(claim), out long value) ? value : null;
}
