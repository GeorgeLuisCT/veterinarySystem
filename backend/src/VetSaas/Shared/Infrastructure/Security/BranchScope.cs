using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;

namespace VetSaas.Shared.Infrastructure.Security;

/// <summary>
/// Sucursales que abarca una consulta ya autorizada por <see cref="IBranchScope"/>. <see cref="Single"/> es la sucursal pedida (o la de
/// la sesión); si es null se trata de «Todas las sucursales» y <see cref="Restrict"/> lista las del usuario (null = toda la clínica,
/// solo para quien administra las sucursales).
/// </summary>
public sealed record BranchFilter(Guid? Single, IReadOnlyList<Guid>? Restrict)
{
    /// <summary>Toda la clínica, sin filtro (uso interno: tareas en segundo plano o administración de sucursales).</summary>
    public static readonly BranchFilter Unrestricted = new(null, null);

    public static BranchFilter One(Guid id) => new(id, null);

    /// <summary>Ids por los que filtrar; null = sin filtro (toda la clínica).</summary>
    public Guid[]? Ids => Single is { } id ? [id] : Restrict?.ToArray();

    public bool IsAll => Single is null;

    /// <summary>¿El filtro incluye esta sucursal?</summary>
    public bool Includes(Guid? branchId) =>
        branchId is { } id && (Single is { } single ? single == id : Restrict is null || Restrict.Contains(id));
}

/// <summary>
/// ALCANCE POR SUCURSAL (único punto): decide sobre qué sucursales puede leer o escribir el usuario de la sesión. Toda sucursal que
/// llegue en una petición (ruta, query o cuerpo) pasa por aquí; ver <c>docs/autorizacion.md</c> → «Alcance por sucursal».
/// <list type="bullet">
/// <item>Sucursales del usuario: las asignadas y activas de su empleado; quien tiene <c>branches.manage</c> (el administrador de la
/// clínica), todas las de la clínica.</item>
/// <item>Sucursal pedida → debe ser suya; si no, 403 <c>FORBIDDEN</c>.</item>
/// <item>«Todas» (UUID nulo, o nada con una sesión sin sucursal) → solo con más de una sucursal y el permiso de la vista consolidada
/// (<c>settings.branch</c> o <c>branches.manage</c>); devuelve solo sus sucursales.</item>
/// <item>Nada → la sucursal de la sesión (que también debe seguir siendo suya).</item>
/// </list>
/// </summary>
public interface IBranchScope
{
    /// <summary>Sucursales a las que el usuario tiene acceso (ordenadas).</summary>
    Task<IReadOnlyList<Guid>> AllowedAsync(CancellationToken ct = default);

    /// <summary>¿Puede ver «Todas las sucursales»? (más de una sucursal y el permiso de la vista consolidada).</summary>
    Task<bool> CanSeeAllAsync(CancellationToken ct = default);

    /// <summary>Filtro de un listado u operación por sucursal con la regla completa (pedida · todas · sesión).</summary>
    Task<BranchFilter> FilterAsync(Guid? requested, CancellationToken ct = default);

    /// <summary>
    /// Catálogos de referencia de la sucursal (laboratorios, quirófanos para elegir): la pedida debe ser suya; sin sucursal, todas las
    /// del usuario (sin exigir el permiso del consolidado, porque no salen de sus propias sedes).
    /// </summary>
    Task<BranchFilter> ReferenceAsync(Guid? requested, CancellationToken ct = default);

    /// <summary>Una sola sucursal obligatoria (escribir, abrir caja): la pedida debe ser suya; sin pedir, la de la sesión.</summary>
    Task<Guid> RequireAsync(Guid? requested, CancellationToken ct = default);

    /// <summary>403 si alguna de las sucursales indicadas no es del usuario (cuerpos con una o varias sucursales).</summary>
    Task EnsureAsync(IEnumerable<Guid?> branchIds, CancellationToken ct = default);

    /// <summary>
    /// Registro pedido por id (o referenciado en el cuerpo): 404 si es de una sucursal fuera del alcance del usuario, para no revelar
    /// que existe en otra sede. Si no existe o no tiene sucursal (de toda la clínica) no hace nada: el servicio responde como siempre.
    /// </summary>
    Task EnsureRecordAsync(BranchRecordKind kind, Guid id, CancellationToken ct = default);
}

public static class BranchScopeExtensions
{
    private sealed record Holder<TId>(TId[] Ids);

    /// <summary>Filtra la consulta por las sucursales del filtro (sin filtro si abarca toda la clínica).</summary>
    public static IQueryable<T> InBranches<T>(this IQueryable<T> query, BranchFilter filter, Expression<Func<T, Guid>> branch) =>
        filter.Ids is { } ids ? query.Where(ContainsLambda(ids, branch)) : query;

    /// <summary>Igual, para una columna de sucursal que admite nulo (las filas sin sucursal quedan fuera si hay filtro).</summary>
    public static IQueryable<T> InBranches<T>(this IQueryable<T> query, BranchFilter filter, Expression<Func<T, Guid?>> branch) =>
        filter.Ids is { } ids ? query.Where(ContainsLambda(ids.Select(i => (Guid?)i).ToArray(), branch)) : query;

    private static Expression<Func<T, bool>> ContainsLambda<T, TId>(TId[] ids, Expression<Func<T, TId>> branch)
    {
        // Las ids viajan como parámetro (no como constante en el SQL).
        Expression list = Expression.Property(Expression.Constant(new Holder<TId>(ids)), nameof(Holder<TId>.Ids));
        Expression body = Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [typeof(TId)], list, branch.Body);
        return Expression.Lambda<Func<T, bool>>(body, branch.Parameters);
    }

    public static Task EnsureAsync(this IBranchScope scope, Guid? branchId, CancellationToken ct = default) =>
        scope.EnsureAsync([branchId], ct);
}

public sealed class BranchScope : IBranchScope
{
    public const string ForeignBranchMessage = "No tienes acceso a esa sucursal";
    public const string AllBranchesMessage =
        "La vista de todas las sucursales requiere acceso a más de una sucursal y permiso para verla";

    /// <summary>Permisos que habilitan la vista consolidada (los mismos que pide el selector del frontend).</summary>
    public static readonly string[] AllBranchesPermissions = [Permissions.SettingsBranch, Permissions.BranchesManage];

    private readonly TenantDbContext _db;
    private readonly ICurrentUser _user;
    private IReadOnlyList<Guid>? _allowed;

    public BranchScope(TenantDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    /// <summary>¿Abarca toda la clínica? (administra las sucursales).</summary>
    private bool WholeClinic => _user.HasPermission(Permissions.BranchesManage);

    public async Task<IReadOnlyList<Guid>> AllowedAsync(CancellationToken ct = default)
    {
        if (_allowed is not null) return _allowed;
        if (!_user.IsAuthenticated) throw new UnauthorizedException();
        if (WholeClinic)
        {
            _allowed = await _db.Branches.AsNoTracking().OrderBy(b => b.Id).Select(b => b.Id).ToListAsync(ct);
        }
        else
        {
            Guid? employeeId = _user.EmployeeId;
            _allowed = employeeId is null
                ? []
                : await _db.EmployeeBranches.AsNoTracking()
                    .Where(eb => eb.EmployeeId == employeeId && eb.Active)
                    .OrderBy(eb => eb.BranchId).Select(eb => eb.BranchId).Distinct().ToListAsync(ct);
        }
        return _allowed;
    }

    public async Task<bool> CanSeeAllAsync(CancellationToken ct = default) =>
        AllBranchesPermissions.Any(_user.HasPermission) && (await AllowedAsync(ct)).Count > 1;

    public async Task<BranchFilter> FilterAsync(Guid? requested, CancellationToken ct = default)
    {
        if (Ids.Has(requested)) return BranchFilter.One(await CheckAsync(requested!.Value, ct));
        // Nada pedido: la sucursal de la sesión. El UUID nulo, o una sesión sin sucursal, es «Todas las sucursales».
        if (requested is null && Ids.Has(_user.BranchId)) return BranchFilter.One(await CheckAsync(_user.BranchId!.Value, ct));
        if (!await CanSeeAllAsync(ct)) throw new ForbiddenException(AllBranchesMessage);
        return All(await AllowedAsync(ct));
    }

    public async Task<BranchFilter> ReferenceAsync(Guid? requested, CancellationToken ct = default)
    {
        if (Ids.Has(requested)) return BranchFilter.One(await CheckAsync(requested!.Value, ct));
        return All(await AllowedAsync(ct));
    }

    public async Task<Guid> RequireAsync(Guid? requested, CancellationToken ct = default)
    {
        Guid? id = Ids.Has(requested) ? requested : Ids.Has(_user.BranchId) ? _user.BranchId : null;
        if (id is null)
            throw new ValidationFailedException("La sucursal es obligatoria", [new FieldError("branchId", "La sucursal es obligatoria")]);
        return await CheckAsync(id.Value, ct);
    }

    public async Task EnsureAsync(IEnumerable<Guid?> branchIds, CancellationToken ct = default)
    {
        foreach (Guid? id in branchIds)
            if (Ids.Has(id)) await CheckAsync(id!.Value, ct);
    }

    public async Task EnsureRecordAsync(BranchRecordKind kind, Guid id, CancellationToken ct = default)
    {
        if (WholeClinic || !Ids.Has(id)) return;
        List<Guid?> branches = await kind.Branches(_db, id).ToListAsync(ct);
        List<Guid> known = branches.Where(b => b is not null).Select(b => b!.Value).ToList();
        if (known.Count == 0) return;
        IReadOnlyList<Guid> allowed = await AllowedAsync(ct);
        if (!known.Any(allowed.Contains)) throw new NotFoundException(kind.NotFoundMessage);
    }

    private async Task<Guid> CheckAsync(Guid branchId, CancellationToken ct)
    {
        if (!(await AllowedAsync(ct)).Contains(branchId)) throw new ForbiddenException(ForeignBranchMessage);
        return branchId;
    }

    private BranchFilter All(IReadOnlyList<Guid> allowed) => WholeClinic ? BranchFilter.Unrestricted : new BranchFilter(null, allowed);
}
