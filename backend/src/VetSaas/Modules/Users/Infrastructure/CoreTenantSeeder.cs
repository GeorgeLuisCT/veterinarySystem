using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Branches.Domain;
using VetSaas.Modules.Employees.Domain;
using VetSaas.Modules.Users.Domain;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Modules.Users.Infrastructure;

/// <summary>
/// Lo mínimo para que una empresa pueda entrar: los roles del sistema y, en el alta, su razón social,
/// la primera sucursal y el administrador inicial (rol Administrador, que tiene todos los permisos).
/// </summary>
public sealed class CoreTenantSeeder : ITenantSeeder
{
    private readonly IPasswordHasher _hasher;

    public CoreTenantSeeder(IPasswordHasher hasher) => _hasher = hasher;

    public int Order => 0;

    public async Task SeedAsync(TenantDbContext db, NewTenant? newTenant, CancellationToken ct)
    {
        // Roles semilla: se crean los que falten (también al agregar uno nuevo en una versión posterior) y reciben sus permisos de
        // fábrica solo si aún no tienen (permissions NULL); después son de la clínica y no se pisan. El administrador siempre tiene todos.
        List<Role> existing = await db.Roles.ToListAsync(ct);
        foreach (SystemRoleInfo seed in SystemRoles.All)
        {
            Role? role = existing.FirstOrDefault(r => r.Code == seed.Code);
            if (role is null)
            {
                db.Roles.Add(new Role
                {
                    Code = seed.Code, Name = seed.Name, Description = seed.Description, IsSystem = true,
                    Permissions = seed.Permissions.ToList(),
                });
                continue;
            }
            role.IsSystem = true;
            if (role.Permissions is null || SystemRoles.IsAdmin(seed.Code)) role.Permissions = seed.Permissions.ToList();
        }
        await db.SaveChangesAsync(ct);

        if (newTenant is null) return;

        var company = new Company
        {
            Name = newTenant.Name.Trim(),
            Industry = string.IsNullOrWhiteSpace(newTenant.Industry) ? "Veterinaria" : newTenant.Industry.Trim(),
        };
        var branch = new Branch
        {
            Name = string.IsNullOrWhiteSpace(newTenant.BranchName) ? "Sucursal principal" : newTenant.BranchName.Trim(),
            Location = string.IsNullOrWhiteSpace(newTenant.BranchLocation) ? "-" : newTenant.BranchLocation.Trim(),
            Company = company,
        };
        db.Branches.Add(branch);

        (string firstName, string lastName) = SplitAdminName(newTenant.AdminName, newTenant.Name.Trim());
        var employee = new Employee
        {
            FirstName = firstName,
            LastName = lastName,
            Email = Emails.Normalize(newTenant.AdminEmail),
            PhoneNumber = string.IsNullOrWhiteSpace(newTenant.ContactPhone) ? null : newTenant.ContactPhone.Trim(),
            Burden = "Administrador",
        };
        employee.EmployeeBranches.Add(new EmployeeBranch { Employee = employee, Branch = branch, Active = true });
        db.Employees.Add(employee);

        var admin = new User
        {
            Email = Emails.Normalize(newTenant.AdminEmail),
            Password = _hasher.Hash(newTenant.AdminPassword),
            Employee = employee,
            IsActive = true,
        };
        admin.Roles.Add(await db.Roles.FirstAsync(r => r.Code == SystemRoles.Admin, ct));
        db.Users.Add(admin);

        await db.SaveChangesAsync(ct);
    }

    private static (string FirstName, string LastName) SplitAdminName(string? adminName, string fallbackLastName)
    {
        string trimmed = (adminName ?? "").Trim();
        if (string.IsNullOrEmpty(trimmed))
            return ("Admin", fallbackLastName);

        string[] parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1
            ? (parts[0], fallbackLastName)
            : (parts[0], string.Join(' ', parts.Skip(1)));
    }
}
