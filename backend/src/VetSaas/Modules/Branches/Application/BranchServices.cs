using Microsoft.Extensions.Caching.Memory;
using VetSaas.Modules.Audit;
using VetSaas.Shared.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Billing.Application;
using VetSaas.Modules.Branches.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Modules.Branches.Application;

public sealed record BranchResponse(Guid Id, string Name, string Location, string TimeZone = TimeZones.DefaultId)
{
    public static BranchResponse From(Branch branch) => new(branch.Id, branch.Name, branch.Location, branch.TimeZone);
}

public sealed record CreateBranchRequest(string? Name, string? Location, string? TimeZone = null);

/// <summary>Edición de una sucursal: nombre, ubicación y zona horaria IANA (p. ej. America/Lima).</summary>
public sealed record UpdateBranchRequest(string? Name, string? Location, string? TimeZone);

public sealed record BranchSummaryResponse(Guid Id, string Name);

public sealed record BranchSelectionRequest(Guid? BranchId);

public sealed record PublicCompanyResponse(string Name, string Industry);

public sealed record LaboratoryResponse(Guid Id, string Name, Guid? BranchId, string? BranchName,
    string? ContactName, string? ContactPhone, string? ContactEmail, string? Notes);

public sealed record OperatingRoomResponse(Guid Id, string Name, Guid? BranchId, string? BranchName, string? Notes);

public interface IBranchService
{
    Task<List<BranchResponse>> GetAllAsync(string? search, CancellationToken ct = default);
    Task<BranchResponse> CreateAsync(CreateBranchRequest request, CancellationToken ct = default);
    Task<BranchResponse> UpdateAsync(Guid id, UpdateBranchRequest request, CancellationToken ct = default);
    Task<List<BranchResponse>> GetByEmployeeAsync(Guid employeeId, CancellationToken ct = default);
    Task<List<LaboratoryResponse>> ListLaboratoriesAsync(Guid? branchId, CancellationToken ct = default);
    Task<List<OperatingRoomResponse>> ListOperatingRoomsAsync(Guid? branchId, CancellationToken ct = default);
}

public sealed class BranchService : IBranchService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IPlanLimitService _planLimits;
    private readonly IMemoryCache _cache;
    private readonly IAuditLog _audit;

    public BranchService(TenantDbContext db, ITenantContext tenant, IPlanLimitService planLimits, IMemoryCache cache, IAuditLog audit)
    {
        _db = db;
        _tenant = tenant;
        _planLimits = planLimits;
        _cache = cache;
        _audit = audit;
    }

    private static string ZoneOrThrow(string? zone)
    {
        string id = string.IsNullOrWhiteSpace(zone) ? TimeZones.DefaultId : zone.Trim();
        if (!TimeZones.IsValid(id))
            throw new ValidationFailedException("La zona horaria no es válida",
                [new FieldError("timeZone", "Usa una zona IANA, por ejemplo America/Lima")]);
        return id;
    }

    public async Task<BranchResponse> UpdateAsync(Guid id, UpdateBranchRequest request, CancellationToken ct = default)
    {
        Branch branch = await _db.Branches.FirstOrDefaultAsync(b => b.Id == id, ct) ?? throw new NotFoundException("Sucursal no encontrada");
        string name = (request.Name ?? branch.Name).Trim();
        string location = (request.Location ?? branch.Location).Trim();
        if (name.Length == 0) throw new BadRequestException("El nombre de la sucursal es obligatorio");
        if (location.Length == 0) throw new BadRequestException("La ubicación de la sucursal es obligatoria");
        string zone = request.TimeZone is null ? branch.TimeZone : ZoneOrThrow(request.TimeZone);
        if (await _db.Branches.AnyAsync(b => b.Name == name && b.Id != id, ct))
            throw new ConflictException("Ya existe una sucursal con ese nombre");

        var before = new { branch.Name, branch.Location, branch.TimeZone };
        branch.Name = name;
        branch.Location = location;
        branch.TimeZone = zone;
        _audit.Stage(AuditEvents.BranchUpdated, "branch", branch.Id.ToString(), $"Modificó la sucursal «{branch.Name}»",
            before: before, after: new { branch.Name, branch.Location, branch.TimeZone }, branchId: branch.Id);
        await _db.SaveChangesAsync(ct);
        DbBranchTimeZoneSource.Invalidate(_cache, _tenant.Schema, branch.Id);
        return BranchResponse.From(branch);
    }

    public async Task<List<BranchResponse>> GetAllAsync(string? search, CancellationToken ct = default)
    {
        IQueryable<Branch> query = _db.Branches.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            string like = $"%{search.Trim()}%";
            query = query.Where(b => EF.Functions.ILike(b.Name, like));
        }
        return await query.OrderBy(b => b.Id).Select(b => new BranchResponse(b.Id, b.Name, b.Location, b.TimeZone)).ToListAsync(ct);
    }

    public async Task<BranchResponse> CreateAsync(CreateBranchRequest request, CancellationToken ct = default)
    {
        if (_tenant.Current is { } currentTenant)
            await _planLimits.AssertCanCreateBranchAsync(currentTenant.Id, ct);

        string name = (request.Name ?? "").Trim();
        string location = (request.Location ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new BadRequestException("El nombre de la sucursal es obligatorio");
        if (string.IsNullOrWhiteSpace(location))
            throw new BadRequestException("La ubicación de la sucursal es obligatoria");

        Company company = await _db.Companies.OrderBy(c => c.Id).FirstOrDefaultAsync(ct)
            ?? throw new BusinessRuleException("No se encontró la configuración de la clínica");

        var branch = new Branch
        {
            Name = name,
            Location = location,
            TimeZone = ZoneOrThrow(request.TimeZone),
            CompanyId = company.Id,
        };
        _db.Branches.Add(branch);
        await _db.SaveChangesAsync(ct);
        return BranchResponse.From(branch);
    }

    public async Task<List<BranchResponse>> GetByEmployeeAsync(Guid employeeId, CancellationToken ct = default) =>
        await _db.EmployeeBranches.AsNoTracking()
            .Where(eb => eb.EmployeeId == employeeId)
            .OrderBy(eb => eb.BranchId)
            .Select(eb => new BranchResponse(eb.Branch.Id, eb.Branch.Name, eb.Branch.Location, eb.Branch.TimeZone))
            .ToListAsync(ct);

    public async Task<List<LaboratoryResponse>> ListLaboratoriesAsync(Guid? branchId, CancellationToken ct = default)
    {
        IQueryable<Laboratory> query = _db.Laboratories.AsNoTracking();
        if (Ids.Has(branchId)) query = query.Where(l => l.BranchId == branchId);
        return await query.OrderBy(l => l.Id)
            .Select(l => new LaboratoryResponse(l.Id, l.Name, l.BranchId, l.Branch.Name,
                l.ContactName, l.ContactPhone, l.ContactEmail, l.Notes))
            .ToListAsync(ct);
    }

    public async Task<List<OperatingRoomResponse>> ListOperatingRoomsAsync(Guid? branchId, CancellationToken ct = default)
    {
        IQueryable<OperatingRoom> query = _db.OperatingRooms.AsNoTracking();
        if (Ids.Has(branchId)) query = query.Where(r => r.BranchId == branchId);
        return await query.OrderBy(r => r.Id)
            .Select(r => new OperatingRoomResponse(r.Id, r.Name, r.BranchId, r.Branch.Name, r.Notes))
            .ToListAsync(ct);
    }
}
