using System.Globalization;
using System.Text;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Users.Domain;
using VetSaas.Shared.Application;
using VetSaas.Modules.Audit;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Modules.Users.Application;

public sealed record RoleResponse(
    long Id,
    string Code,
    string Name,
    string? Description,
    bool IsSystem,
    /// <summary>El administrador siempre tiene todos los permisos: no se edita.</summary>
    bool Locked,
    IReadOnlyList<string> Permissions,
    int Users);

public sealed record PermissionGroupResponse(string Group, IReadOnlyList<PermissionInfo> Permissions);

public sealed record RoleRequest(string? Name, string? Description, List<string>? Permissions);

public sealed class RoleRequestValidator : AbstractValidator<RoleRequest>
{
    public RoleRequestValidator()
    {
        RuleFor(r => r.Name).Must(n => !string.IsNullOrWhiteSpace(n) && n.Trim().Length <= 80)
            .WithMessage("El nombre es obligatorio (hasta 80 caracteres)");
        RuleFor(r => r.Description).MaximumLength(250).WithMessage("La descripción admite hasta 250 caracteres");
        RuleFor(r => r.Permissions).NotNull().WithMessage("Indica los permisos del rol");
        RuleForEach(r => r.Permissions).Must(p => p is not null && Permissions.Exists(p))
            .WithMessage((_, p) => $"El permiso «{p}» no existe");
    }
}

/// <summary>Roles editables de la clínica (ADR 0003 §6). Los cambios de permisos valen desde la siguiente renovación de sesión (≤ 15 min).</summary>
public interface IRoleService
{
    Task<List<RoleResponse>> ListAsync(CancellationToken ct = default);
    IReadOnlyList<PermissionGroupResponse> Catalog();
    Task<RoleResponse> CreateAsync(RoleRequest request, CancellationToken ct = default);
    Task<RoleResponse> UpdateAsync(long id, RoleRequest request, CancellationToken ct = default);
    Task DeleteAsync(long id, CancellationToken ct = default);
}

public sealed class RoleService : IRoleService
{
    private readonly TenantDbContext _db;
    private readonly IAuditLog _audit;

    public RoleService(TenantDbContext db, IAuditLog audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<List<RoleResponse>> ListAsync(CancellationToken ct = default)
    {
        List<Role> roles = await _db.Roles.AsNoTracking().OrderByDescending(r => r.IsSystem).ThenBy(r => r.Name).ToListAsync(ct);
        Dictionary<long, int> users = await _db.Users
            .SelectMany(u => u.Roles.Select(r => r.Id))
            .GroupBy(id => id)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        return roles.Select(r => ToResponse(r, users.GetValueOrDefault(r.Id))).ToList();
    }

    public IReadOnlyList<PermissionGroupResponse> Catalog() => Permissions.All
        .GroupBy(p => p.Group)
        .Select(g => new PermissionGroupResponse(g.Key, g.ToList()))
        .ToList();

    public async Task<RoleResponse> CreateAsync(RoleRequest request, CancellationToken ct = default)
    {
        string name = request.Name!.Trim();
        await AssertNameFreeAsync(name, null, ct);
        var role = new Role
        {
            Code = await NewCodeAsync(name, ct),
            Name = name,
            Description = Clean(request.Description),
            IsSystem = false,
            Permissions = Normalize(request.Permissions),
        };
        _db.Roles.Add(role);
        _audit.Stage(AuditEvents.RoleCreated, "role", role.Code, $"Creó el rol «{role.Name}»",
            after: new { role.Code, role.Name, role.Permissions });
        await _db.SaveChangesAsync(ct);
        return ToResponse(role, 0);
    }

    public async Task<RoleResponse> UpdateAsync(long id, RoleRequest request, CancellationToken ct = default)
    {
        Role role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Rol no encontrado");
        if (SystemRoles.IsAdmin(role.Code))
            throw new BusinessRuleException("El rol Administrador siempre tiene todos los permisos y no se modifica");

        string name = request.Name!.Trim();
        await AssertNameFreeAsync(name, id, ct);
        var before = new { role.Name, role.Description, Permissions = role.Permissions?.ToList() };
        role.Name = name;
        role.Description = Clean(request.Description);
        role.Permissions = Normalize(request.Permissions);
        _audit.Stage(AuditEvents.RoleUpdated, "role", role.Code, $"Modificó el rol «{role.Name}»",
            before: before, after: new { role.Name, role.Description, role.Permissions });
        await _db.SaveChangesAsync(ct);
        int users = await _db.Users.CountAsync(u => u.Roles.Any(r => r.Id == id), ct);
        return ToResponse(role, users);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        Role role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Rol no encontrado");
        if (role.IsSystem) throw new BusinessRuleException("Los roles del sistema no se eliminan; puedes cambiar sus permisos");
        if (await _db.Users.AnyAsync(u => u.Roles.Any(r => r.Id == id), ct))
            throw new BusinessRuleException("El rol tiene usuarios asignados. Quítaselo antes de eliminarlo");
        _db.Roles.Remove(role);
        _audit.Stage(AuditEvents.RoleDeleted, "role", role.Code, $"Eliminó el rol «{role.Name}»",
            before: new { role.Code, role.Name, role.Permissions });
        await _db.SaveChangesAsync(ct);
    }

    private async Task AssertNameFreeAsync(string name, long? exceptId, CancellationToken ct)
    {
        string lower = name.ToLowerInvariant();
        if (await _db.Roles.AnyAsync(r => r.Name.ToLower() == lower && r.Id != exceptId, ct))
            throw new ConflictException("Ya existe un rol con ese nombre");
    }

    /// <summary>ROLE_X_&lt;NOMBRE&gt; sin tildes ni espacios; si ya existe, con un número al final.</summary>
    private async Task<string> NewCodeAsync(string name, CancellationToken ct)
    {
        string normalized = name.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(c) ? char.ToUpperInvariant(c) : '_');
        }
        string slug = string.Join('_', sb.ToString().Split('_', StringSplitOptions.RemoveEmptyEntries));
        if (slug.Length == 0) slug = "ROL";
        string baseCode = "ROLE_X_" + (slug.Length > 40 ? slug[..40] : slug);
        string code = baseCode;
        for (int i = 2; await _db.Roles.AnyAsync(r => r.Code == code, ct); i++) code = $"{baseCode}_{i}";
        return code;
    }

    private static List<string> Normalize(IEnumerable<string>? permissions) =>
        (permissions ?? []).Where(Permissions.Exists).Distinct().Order(StringComparer.Ordinal).ToList();

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static RoleResponse ToResponse(Role role, int users) => new(role.Id, role.Code, role.Name, role.Description,
        role.IsSystem, SystemRoles.IsAdmin(role.Code), RolePermissions.Effective([role]), users);
}
