using VetSaas.Modules.Fieldwork.Application;
using VetSaas.Modules.Fieldwork.Domain;
using VetSaas.Shared.Infrastructure.Validation;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Modules.Fieldwork.Endpoints;

/// <summary>Trabajo de campo. Acceso por AccessRules (/api/fieldwork/**, /api/farms/**, /api/geo-zones/**: ADMIN, MANAGER, VETERINARIAN).</summary>
public static class FieldworkEndpoints
{
    public static void MapFieldworkEndpoints(this IEndpointRouteBuilder app)
    {
        // ---- Zonas ----
        var zones = app.MapGroup("/api/geo-zones").WithTags("Fieldwork");
        zones.MapGet("/", async (IGeoZoneService s, CancellationToken ct, int page = 0, int size = 10, string? q = null, string? type = null,
            Guid? parentId = null, bool? active = null) => Results.Ok(await s.ListAsync(page, size, q, type, parentId, active, ct)));
        zones.MapGet("/detail", async (Guid id, IGeoZoneService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        zones.MapPost("/", async (CreateGeoZoneRequest r, IGeoZoneService s, CancellationToken ct) => Results.Ok(await s.CreateAsync(r, ct)))
            .Validate<CreateGeoZoneRequest>();
        zones.MapPut("/", async (Guid id, UpdateGeoZoneRequest r, IGeoZoneService s, CancellationToken ct) => Results.Ok(await s.UpdateAsync(id, r, ct)))
            .Validate<UpdateGeoZoneRequest>();
        zones.MapDelete("/", async (Guid id, IGeoZoneService s, CancellationToken ct) => Results.Ok(await s.DeleteAsync(id, ct)));

        // ---- Fincas ----
        var farms = app.MapGroup("/api/farms").WithTags("Fieldwork");
        farms.MapGet("/", async (IFarmService s, CancellationToken ct, int page = 0, int size = 10, string? q = null, Guid? customerId = null,
            Guid? zoneId = null) => Results.Ok(await s.ListAsync(page, size, q, customerId, zoneId, ct)));
        farms.MapGet("/detail", async (Guid id, IFarmService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        farms.MapGet("/quick-search", async (IFarmService s, CancellationToken ct, string? q = null, Guid? zoneId = null) =>
            Results.Ok(await s.QuickSearchAsync(q, zoneId, ct)));
        farms.MapPost("/", async (CreateFarmRequest r, IFarmService s, CancellationToken ct) => Results.Ok(await s.CreateAsync(r, ct)))
            .Validate<CreateFarmRequest>();
        farms.MapPut("/", async (Guid id, UpdateFarmRequest r, IFarmService s, CancellationToken ct) => Results.Ok(await s.UpdateAsync(id, r, ct)))
            .Validate<UpdateFarmRequest>();
        farms.MapDelete("/", async (Guid id, IFarmService s, CancellationToken ct) => Results.Ok(await s.DeleteAsync(id, ct)));

        // ---- Vehículos ----
        var vehicles = app.MapGroup("/api/fieldwork/vehicles").WithTags("Fieldwork");
        vehicles.MapGet("/", async (IVehicleService s, CancellationToken ct) => Results.Ok(await s.ListAsync(ct)));
        vehicles.MapGet("/detail", async (Guid id, IVehicleService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        vehicles.MapGet("/quick-search", async (IVehicleService s, CancellationToken ct, string? q = null, bool? onlyActive = null) =>
            Results.Ok(await s.QuickSearchAsync(q, onlyActive, ct)));
        vehicles.MapPost("/", async (CreateVehicleRequest r, IVehicleService s, IBranchScope scope, CancellationToken ct) =>
        {
            await scope.EnsureAsync(r.HomeBranchId, ct);
            return Results.Ok(await s.CreateAsync(r, ct));
        }).Validate<CreateVehicleRequest>();
        vehicles.MapPut("/", async (Guid id, UpdateVehicleRequest r, IVehicleService s, IBranchScope scope, CancellationToken ct) =>
        {
            await scope.EnsureAsync(r.HomeBranchId, ct);
            return Results.Ok(await s.UpdateAsync(id, r, ct));
        }).Validate<UpdateVehicleRequest>();
        vehicles.MapDelete("/", async (Guid id, IVehicleService s, CancellationToken ct) => Results.Ok(await s.DeleteAsync(id, ct)));
        vehicles.MapGet("/stock", async (Guid vehicleId, IVehicleService s, CancellationToken ct, int page = 0, int size = 10) =>
            Results.Ok(await s.StockAsync(vehicleId, page, size, ct)));
        vehicles.MapPost("/stock/adjust", async (AdjustVehicleStockRequest r, IVehicleService s, CancellationToken ct, Guid? employeeId = null) =>
            Results.Ok(await s.AdjustStockAsync(r, employeeId, ct))).Validate<AdjustVehicleStockRequest>();
        vehicles.MapGet("/movements", async (IVehicleService s, CancellationToken ct, Guid? vehicleId = null, int page = 0, int size = 10) =>
            Results.Ok(await s.MovementsAsync(vehicleId, page, size, ct)));
        vehicles.MapPost("/pings", async (CreateVehiclePingRequest r, IVehicleService s, CancellationToken ct) => Results.Ok(await s.CreatePingAsync(r, ct)))
            .Validate<CreateVehiclePingRequest>();
        vehicles.MapGet("/pings", async (Guid vehicleId, DateTime from, DateTime to, IVehicleService s, CancellationToken ct, int page = 0, int size = 10) =>
            Results.Ok(await s.PingsAsync(vehicleId, from, to, page, size, ct)));

        // ---- Visitas ----
        var visits = app.MapGroup("/api/fieldwork/visits").WithTags("Fieldwork");
        visits.MapGet("/", async (IFieldVisitService s, CancellationToken ct, int page = 0, int size = 10, string? q = null, FieldVisitStatus? status = null,
                Guid? vetId = null, Guid? farmId = null, Guid? zoneId = null, Guid? vehicleId = null, DateTime? from = null, DateTime? to = null) =>
            Results.Ok(await s.ListAsync(page, size, q, status, vetId, farmId, zoneId, vehicleId, from, to, ct)));
        visits.MapGet("/detail", async (Guid id, IFieldVisitService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        visits.MapPost("/", async (CreateFieldVisitRequest r, IFieldVisitService s, CancellationToken ct) => Results.Ok(await s.CreateAsync(r, ct)))
            .Validate<CreateFieldVisitRequest>();
        visits.MapPut("/", async (Guid id, UpdateFieldVisitRequest r, IFieldVisitService s, CancellationToken ct) => Results.Ok(await s.UpdateAsync(id, r, ct)))
            .Validate<UpdateFieldVisitRequest>();
        visits.MapDelete("/", async (Guid id, IFieldVisitService s, CancellationToken ct) => Results.Ok(await s.DeleteAsync(id, ct)));
        visits.MapPost("/service-item", async (Guid visitId, AddServiceItemRequest r, IFieldVisitService s, CancellationToken ct) =>
            Results.Ok(await s.AddServiceItemAsync(visitId, r, ct))).Validate<AddServiceItemRequest>();
        visits.MapPatch("/report", async (Guid visitId, UpdateFieldVisitReportRequest r, IFieldVisitService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateReportAsync(visitId, r, ct))).Validate<UpdateFieldVisitReportRequest>();
        visits.MapPost("/product-usage", async (Guid visitId, AddProductUsageRequest r, IFieldVisitService s, CancellationToken ct, Guid? performedById = null) =>
            Results.Ok(await s.AddProductUsageAsync(visitId, r, performedById, ct))).Validate<AddProductUsageRequest>();
        visits.MapPost("/attachment", async (Guid visitId, AddAttachmentRequest r, IFieldVisitService s, CancellationToken ct) =>
            Results.Ok(await s.AddAttachmentAsync(visitId, r, ct))).Validate<AddAttachmentRequest>();
        visits.MapPut("/biosecurity", async (Guid visitId, SetBiosecurityRequest r, IFieldVisitService s, CancellationToken ct) =>
            Results.Ok(await s.SetBiosecurityAsync(visitId, r, ct)));
        visits.MapPatch("/status", async (Guid visitId, UpdateFieldVisitStatusRequest r, IFieldVisitService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateStatusAsync(visitId, r.Status!.Value, ct))).Validate<UpdateFieldVisitStatusRequest>();

        // ---- Tareas ----
        var tasks = app.MapGroup("/api/fieldwork/tasks").WithTags("Fieldwork");
        tasks.MapGet("/", async (IFieldTaskService s, CancellationToken ct, int page = 0, int size = 10, string? q = null, FieldTaskStatus? status = null,
                string? priority = null, Guid? assignedToId = null, Guid? farmId = null, Guid? zoneId = null, DateTime? dueFrom = null,
                DateTime? dueTo = null) =>
            Results.Ok(await s.ListAsync(page, size, q, status, priority, assignedToId, farmId, zoneId, dueFrom, dueTo, ct)));
        tasks.MapGet("/detail", async (Guid id, IFieldTaskService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        tasks.MapPost("/", async (CreateFieldTaskRequest r, IFieldTaskService s, CancellationToken ct, Guid? createdById = null) =>
            Results.Ok(await s.CreateAsync(r, createdById, ct))).Validate<CreateFieldTaskRequest>();
        tasks.MapPut("/", async (Guid id, UpdateFieldTaskRequest r, IFieldTaskService s, CancellationToken ct) => Results.Ok(await s.UpdateAsync(id, r, ct)))
            .Validate<UpdateFieldTaskRequest>();
        tasks.MapDelete("/", async (Guid id, IFieldTaskService s, CancellationToken ct) => Results.Ok(await s.DeleteAsync(id, ct)));
        tasks.MapPost("/assign", async (Guid taskId, AssignFieldTaskRequest r, IFieldTaskService s, CancellationToken ct, Guid? assignedById = null) =>
            Results.Ok(await s.AssignAsync(taskId, r, assignedById, ct))).Validate<AssignFieldTaskRequest>();

        // ---- Rutas y estado del equipo ----
        var routes = app.MapGroup("/api/fieldwork/route-days").WithTags("Fieldwork");
        routes.MapGet("/", async (DateOnly date, IFieldRouteService s, CancellationToken ct) => Results.Ok(await s.ListByDateAsync(date, ct)));
        routes.MapPost("/", async (CreateFieldRouteDayRequest r, IFieldRouteService s, CancellationToken ct) => Results.Ok(await s.CreateAsync(r, ct)))
            .Validate<CreateFieldRouteDayRequest>();

        var team = app.MapGroup("/api/fieldwork/team-status").WithTags("Fieldwork");
        team.MapGet("/", async (ITeamStatusService s, CancellationToken ct) => Results.Ok(await s.ListAsync(ct)));
        team.MapPut("/", async (SetTeamStatusRequest r, ITeamStatusService s, CancellationToken ct) => Results.Ok(await s.SetAsync(r, ct)))
            .Validate<SetTeamStatusRequest>();
    }
}
