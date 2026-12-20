using VetSaas.Modules.Branches.Application;
using VetSaas.Modules.Employees.Application;
using VetSaas.Modules.Users.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Http;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Validation;

namespace VetSaas.Modules.Employees.Endpoints;

public static class EmployeeEndpoints
{
    public static void MapEmployeeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/employees").WithTags("Employees");

        group.MapPost("/create", async (EmployeeCreateRequest request, IEmployeeService service, IBranchScope scope, CancellationToken ct) =>
        {
            await scope.EnsureAsync((request.BranchIds ?? []).Select(id => (Guid?)id), ct);
            return Results.Ok(await service.CreateAsync(request, ct));
        }).Validate<EmployeeCreateRequest>();

        group.MapGet("/get", async (Guid id, IEmployeeService service, CancellationToken ct) =>
            Results.Ok(await service.GetAsync(id, ct)));

        group.MapGet("/", async (IEmployeeService service, IBranchScope scope, CancellationToken ct,
                int page = 0, int size = 10, string? q = null, Guid? branchId = null, bool? active = null) =>
            Results.Ok(await service.ListAsync(page, size, q, await scope.FilterAsync(branchId, ct), await scope.ReferenceAsync(null, ct),
                active, ct)));

        // Selector de personal (catálogo de referencia): sin sucursal, el personal de las sucursales del usuario.
        group.MapGet("/quick-search", async (string name, IEmployeeService service, IBranchScope scope, CancellationToken ct,
                Guid? branchId = null) =>
            Results.Ok(await service.QuickSearchAsync(name, await scope.ReferenceAsync(branchId, ct), ct)));

        group.MapPut("/update", async (EmployeeUpdateRequest request, IEmployeeService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateAsync(request, ct)))
            .Validate<EmployeeUpdateRequest>();

        group.MapDelete("/soft-delete", async (Guid id, IEmployeeService service, IBranchScope scope, CancellationToken ct,
            Guid? branchId = null) =>
        {
            await service.SoftDeleteAsync(id, await scope.FilterAsync(branchId, ct), ct);
            return Results.Ok(new MessageResponse("Empleado desactivado correctamente"));
        });

        group.MapDelete("/hard-delete", async (Guid id, IEmployeeService service, CancellationToken ct) =>
        {
            await service.HardDeleteAsync(id, ct);
            return Results.Ok(new MessageResponse("Empleado eliminado permanentemente"));
        });

        group.MapPut("/restore", async (Guid id, IEmployeeService service, IBranchScope scope, CancellationToken ct,
                Guid? branchId = null) =>
            Results.Ok(await service.RestoreAsync(id, await scope.FilterAsync(branchId, ct), ct)));

        group.MapGet("/by-roles", async (QueryList<string> roles, ICurrentUser current, IBranchScope scope, IEmployeeService service,
            CancellationToken ct) =>
        {
            if (current.BranchId is null) return Results.BadRequest();
            return Results.Ok(await service.GetByUserRolesAndBranchAsync(roles, await scope.RequireAsync(null, ct), ct));
        });

        var branches = app.MapGroup("/api/branches").WithTags("Branches");

        branches.MapGet("/", async (IBranchService service, CancellationToken ct, string? search = null) =>
            Results.Ok(await service.GetAllAsync(search, ct)));

        branches.MapPost("/", async (CreateBranchRequest request, IBranchService service, CancellationToken ct) =>
        {
            BranchResponse created = await service.CreateAsync(request, ct);
            return Results.Created($"/api/branches/{created.Id}", created);
        });

        branches.MapPut("/{id:guid}", async (Guid id, UpdateBranchRequest request, IBranchService service, IBranchScope scope,
            CancellationToken ct) =>
        {
            await scope.EnsureAsync(id, ct);
            return Results.Ok(await service.UpdateAsync(id, request, ct));
        });

        branches.MapGet("/by-employee", async (ICurrentUser current, IBranchService service, CancellationToken ct) =>
            Results.Ok(await service.GetByEmployeeAsync(current.RequireEmployeeId(), ct)));

        // Catálogos de referencia: sin sucursal, los de las sucursales del usuario.
        app.MapGet("/api/laboratories", async (IBranchService service, IBranchScope scope, CancellationToken ct, Guid? branchId = null) =>
            Results.Ok(await service.ListLaboratoriesAsync(await scope.ReferenceAsync(branchId, ct), ct))).WithTags("Branches");

        app.MapGet("/api/operating-rooms", async (IBranchService service, IBranchScope scope, CancellationToken ct,
                Guid? branchId = null) =>
            Results.Ok(await service.ListOperatingRoomsAsync(await scope.ReferenceAsync(branchId, ct), ct))).WithTags("Branches");
    }
}
