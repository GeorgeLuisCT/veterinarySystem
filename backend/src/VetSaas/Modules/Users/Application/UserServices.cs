using VetSaas.Modules.Audit;
using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Billing.Application;
using VetSaas.Modules.Branches.Application;
using VetSaas.Modules.Employees.Domain;
using VetSaas.Modules.Users.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Modules.Users.Application;

public interface IUserService
{
    Task<UserInfoResponse> GetUserInfoAsync(Guid userId, Guid? branchId, CancellationToken ct = default);
    Task<UserDetailResponse> GetUserDetailAsync(Guid userId, CancellationToken ct = default);
    Task<PaginatedResponse<UserSummaryResponse>> GetAllUsersAsync(BranchFilter branches, bool active, int page, int size,
        string? query, CancellationToken ct = default);
    Task<UserSummaryResponse> UpdateUserStatusAsync(Guid userId, bool active, Guid? actorUserId, CancellationToken ct = default);
    Task DeleteUserAsync(Guid userId, Guid? actorUserId, CancellationToken ct = default);
    Task<UserSummaryResponse> RegisterUserAsync(RegisterRequest request, CancellationToken ct = default);
    Task<UserSummaryResponse> UpdateUserEmailAsync(Guid userId, string email, CancellationToken ct = default);
    Task<UserDetailResponse> UpdateUserRolesAsync(Guid userId, IReadOnlyCollection<string> roles, Guid? actorUserId,
        CancellationToken ct = default);
}

public sealed class UserService : IUserService
{
    private readonly TenantDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly ITenantContext _tenant;
    private readonly IPlanLimitService _planLimits;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLog _audit;

    public UserService(TenantDbContext db, IPasswordHasher hasher, ITenantContext tenant, IPlanLimitService planLimits,
        ICurrentUser currentUser, IAuditLog audit)
    {
        _audit = audit;
        _db = db;
        _hasher = hasher;
        _tenant = tenant;
        _planLimits = planLimits;
        _currentUser = currentUser;
    }

    /// <summary>Roles por código; 404 si alguno no existe.</summary>
    private async Task<List<Role>> ResolveRolesAsync(IReadOnlyCollection<string> codes, CancellationToken ct)
    {
        List<string> wanted = codes.Select(c => c.Trim()).Where(c => c.Length > 0).Distinct().ToList();
        List<Role> roles = await _db.Roles.Where(r => wanted.Contains(r.Code)).ToListAsync(ct);
        string? missing = wanted.FirstOrDefault(code => roles.All(r => r.Code != code));
        if (missing is not null) throw new NotFoundException("No existe el rol " + missing);
        if (roles.Count == 0) throw new ValidationFailedException("Debes seleccionar al menos un rol",
            [new FieldError("roles", "Debes seleccionar al menos un rol")]);
        return roles;
    }

    private IQueryable<User> Bundle() => _db.Users
        .Include(u => u.Roles)
        .Include(u => u.Employee).ThenInclude(e => e.EmployeeBranches).ThenInclude(eb => eb.Branch)
        .AsSplitQuery();

    private async Task<User> RequireAsync(Guid userId, CancellationToken ct) =>
        await Bundle().FirstOrDefaultAsync(u => u.Id == userId, ct) ?? throw new NotFoundException("User not found");

    public async Task<UserInfoResponse> GetUserInfoAsync(Guid userId, Guid? branchId, CancellationToken ct = default)
    {
        User user = await Bundle().AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("User not found");
        Employee employee = user.Employee;
        List<BranchResponse> branches = employee.EmployeeBranches.OrderBy(eb => eb.BranchId)
            .Select(eb => BranchResponse.From(eb.Branch)).ToList();

        BranchResponse selected = !Ids.Has(branchId)
            ? new BranchResponse(Guid.Empty, "Todas las sucursales", "-")
            : branches.FirstOrDefault(b => b.Id == branchId)
              ?? throw new NotFoundException("Sucursal no encontrada para este usuario");

        return new UserInfoResponse(user.Id, user.Email, user.Roles.Select(r => r.Code).ToList(), RolePermissions.Effective(user.Roles),
            selected, employee.Id, employee.FirstName, employee.LastName, employee.Email, employee.PhoneNumber, employee.Burden, branches,
            _currentUser.ImpersonatedBy);
    }

    public async Task<UserDetailResponse> GetUserDetailAsync(Guid userId, CancellationToken ct = default)
    {
        User user = await Bundle().AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("User not found");
        Employee employee = user.Employee;
        return new UserDetailResponse(user.Id, user.Email, user.IsActive, user.Roles.Select(r => r.Code).ToList(),
            employee.Id, employee.FirstName, employee.LastName, employee.Email, employee.PhoneNumber, employee.Burden,
            employee.EmployeeBranches.OrderBy(eb => eb.BranchId).Select(eb => BranchResponse.From(eb.Branch)).ToList());
    }

    public async Task<PaginatedResponse<UserSummaryResponse>> GetAllUsersAsync(BranchFilter branches, bool active, int page,
        int size, string? query, CancellationToken ct = default)
    {
        IQueryable<User> users = _db.Users.AsNoTracking().Where(u => u.IsActive == active);
        if (branches.Ids is { } ids)
            users = users.Where(u => u.Employee.EmployeeBranches.Any(eb => eb.Active && ids.Contains(eb.BranchId)));
        if (!string.IsNullOrWhiteSpace(query))
        {
            string like = $"%{query.Trim()}%";
            users = users.Where(u =>
                EF.Functions.ILike(u.Email, like) ||
                EF.Functions.ILike(u.Employee.FirstName, like) ||
                EF.Functions.ILike(u.Employee.LastName, like) ||
                EF.Functions.ILike(u.Employee.Email, like) ||
                EF.Functions.ILike(u.Employee.PhoneNumber ?? "", like));
        }

        page = Math.Max(page, 0);
        size = Math.Max(size, 1);
        long total = await users.LongCountAsync(ct);
        List<User> rows = await users.OrderBy(u => u.Id).Skip(page * size).Take(size)
            .Include(u => u.Roles)
            .Include(u => u.Employee).ThenInclude(e => e.EmployeeBranches).ThenInclude(eb => eb.Branch)
            .AsSplitQuery()
            .ToListAsync(ct);
        return PaginatedResponse<UserSummaryResponse>.Of(rows.Select(ToSummary).ToList(), total, page, size);
    }

    public async Task<UserSummaryResponse> UpdateUserStatusAsync(Guid userId, bool active, Guid? actorUserId,
        CancellationToken ct = default)
    {
        User user = await RequireAsync(userId, ct);
        if (!active)
        {
            AssertNotSelf(userId, actorUserId, "desactivar");
            await AssertNotLastAdminAsync(user, "desactivar", ct);
        }
        bool was = user.IsActive;
        user.IsActive = active;
        if (was != active)
            _audit.Stage(active ? AuditEvents.UserEnabled : AuditEvents.UserDisabled, "user", user.Id.ToString(),
                $"{(active ? "Activó" : "Desactivó")} al usuario {user.Email}", new { active = was }, new { active });
        await _db.SaveChangesAsync(ct);
        if (!active) await UserSessions.RevokeAllAsync(_db, userId, "user_disabled", ct);
        return ToSummary(user);
    }

    public async Task DeleteUserAsync(Guid userId, Guid? actorUserId, CancellationToken ct = default)
    {
        User user = await RequireAsync(userId, ct);
        AssertNotSelf(userId, actorUserId, "eliminar");
        await AssertNotLastAdminAsync(user, "eliminar", ct);
        if (user.Employee.EmployeeBranches.Any(eb => eb.Active))
            throw new BusinessRuleException("No se puede eliminar el usuario porque el empleado asociado tiene sucursales activas.");
        _db.Users.Remove(user);
        _audit.Stage(AuditEvents.UserDeleted, "user", user.Id.ToString(), $"Eliminó al usuario {user.Email}",
            before: new { user.Email, roles = user.Roles.Select(r => r.Code).ToList() });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<UserSummaryResponse> RegisterUserAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (_tenant.Current is { } currentTenant)
            await _planLimits.AssertCanCreateUserAsync(currentTenant.Id, ct);

        string email = Emails.Normalize(request.Email);
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("Ya existe un usuario con ese correo en la clínica");

        Employee employee = await _db.Employees
                                .Include(e => e.EmployeeBranches).ThenInclude(eb => eb.Branch)
                                .FirstOrDefaultAsync(e => e.Id == request.EmployeeId, ct)
                            ?? throw new NotFoundException("Employee not found");
        if (await _db.Users.AnyAsync(u => u.EmployeeId == employee.Id, ct))
            throw new BadRequestException("El empleado ya tiene un usuario asociado");

        List<Role> roles = await ResolveRolesAsync(request.Roles!, ct);

        var user = new User
        {
            Email = email,
            Password = _hasher.Hash(request.Password!),
            IsActive = true,
            Employee = employee,
        };
        foreach (Role role in roles) user.Roles.Add(role);
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
        _audit.Stage(AuditEvents.UserCreated, "user", user.Id.ToString(), $"Creó el usuario {user.Email}",
            after: new { user.Email, user.EmployeeId, roles = roles.Select(r => r.Code).ToList() });
        await _db.SaveChangesAsync(ct);
        return ToSummary(user);
    }

    public async Task<UserSummaryResponse> UpdateUserEmailAsync(Guid userId, string email, CancellationToken ct = default)
    {
        User user = await RequireAsync(userId, ct);
        string normalized = Emails.Normalize(email);
        if (normalized == user.Email) return ToSummary(user);
        if (await _db.Users.AnyAsync(u => u.Email == normalized && u.Id != userId, ct))
            throw new ConflictException("Ya existe un usuario con ese correo en la clínica");
        _audit.Stage(AuditEvents.UserEmailChanged, "user", user.Id.ToString(), $"Cambió el correo de acceso de {user.Email} a {normalized}",
            new { email = user.Email }, new { email = normalized });
        user.Email = normalized;
        await _db.SaveChangesAsync(ct);
        return ToSummary(user);
    }

    public async Task<UserDetailResponse> UpdateUserRolesAsync(Guid userId, IReadOnlyCollection<string> roles, Guid? actorUserId,
        CancellationToken ct = default)
    {
        User user = await RequireAsync(userId, ct);
        List<Role> newRoles = await ResolveRolesAsync(roles, ct);
        List<string> before = user.Roles.Select(r => r.Code).Order().ToList();
        List<string> after = newRoles.Select(r => r.Code).Order().ToList();
        if (!before.SequenceEqual(after))
        {
            if (before.Contains(SystemRoles.Admin) && !after.Contains(SystemRoles.Admin))
            {
                AssertNotSelf(userId, actorUserId, "quitar el rol Administrador a");
                await AssertNotLastAdminAsync(user, "quitar el rol Administrador", ct);
            }
            user.Roles.Clear();
            foreach (Role role in newRoles) user.Roles.Add(role);
            _audit.Stage(AuditEvents.UserRolesChanged, "user", user.Id.ToString(), $"Cambió los roles de {user.Email}",
                new { roles = before }, new { roles = after });
            await _db.SaveChangesAsync(ct);
        }
        return await GetUserDetailAsync(userId, ct);
    }

    private static void AssertNotSelf(Guid userId, Guid? actorUserId, string action)
    {
        if (actorUserId == userId)
            throw new BusinessRuleException($"No puedes {action} tu propio usuario");
    }

    /// <summary>El sistema no puede quedarse sin ningún administrador activo.</summary>
    private async Task AssertNotLastAdminAsync(User user, string action, CancellationToken ct)
    {
        bool isAdmin = user.IsActive && user.Roles.Any(r => r.Code == SystemRoles.Admin);
        if (!isAdmin) return;
        long activeAdmins = await _db.Users.LongCountAsync(
            u => u.IsActive && u.Roles.Any(r => r.Code == SystemRoles.Admin), ct);
        if (activeAdmins <= 1)
            throw new BusinessRuleException($"No se puede {action} al único administrador activo del sistema");
    }

    private static UserSummaryResponse ToSummary(User user)
    {
        Employee employee = user.Employee;
        string branchNames = string.Join(", ", employee.EmployeeBranches.Select(eb => eb.Branch.Name).Distinct());
        return new UserSummaryResponse(user.Id, user.Email, user.Roles.Count,
            $"{employee.FirstName} {employee.LastName}", employee.Email, employee.PhoneNumber, employee.Burden,
            branchNames, user.IsActive);
    }
}
