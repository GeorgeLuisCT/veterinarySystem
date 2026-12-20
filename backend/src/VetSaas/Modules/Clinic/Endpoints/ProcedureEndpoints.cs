using VetSaas.Modules.Clinic.Application;
using VetSaas.Modules.Clinic.Domain;
using VetSaas.Modules.Customers.Domain;
using VetSaas.Shared.Infrastructure.Http;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Validation;

namespace VetSaas.Modules.Clinic.Endpoints;

public static class ProcedureEndpoints
{
    public static void MapClinicProcedureEndpoints(this IEndpointRouteBuilder app)
    {
        // ---- Jaulas ----
        var cages = app.MapGroup("/api/cages").WithTags("Hospitalization");
        cages.MapGet("/", async (ICageService s, IBranchScope scope, CancellationToken ct, Guid? branchId = null, string? name = null, string? size = null,
                bool? isOccupied = null, int page = 0, int pageSize = 10) =>
            Results.Ok(await s.ListAsync(await scope.FilterAsync(branchId, ct), name, size, isOccupied, page, pageSize, ct)));
        cages.MapGet("/{id:guid}", async (Guid id, ICageService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        cages.MapPost("/", async (CageRequest r, ICageService s, IBranchScope scope, CancellationToken ct) =>
        {
            await scope.EnsureAsync(r.BranchId, ct);
            return Results.Json(await s.CreateAsync(r, ct), statusCode: StatusCodes.Status201Created);
        }).Validate<CageRequest>();
        cages.MapPut("/{id:guid}", async (Guid id, CageRequest r, ICageService s, IBranchScope scope, CancellationToken ct) =>
        {
            await scope.EnsureAsync(r.BranchId, ct);
            return Results.Ok(await s.UpdateAsync(id, r, ct));
        }).Validate<CageRequest>();
        cages.MapDelete("/{id:guid}", async (Guid id, ICageService s, CancellationToken ct) =>
        {
            await s.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        // ---- Hospitalización ----
        var hosp = app.MapGroup("/api/hospitalizations").WithTags("Hospitalization");
        hosp.MapGet("/", async (IHospitalizationService s, IBranchScope scope, CancellationToken ct, Guid? branchId = null, Guid? animalId = null, Guid? cageId = null,
                QueryList<HospitalizationStatus>? statuses = null, DateOnly? startDate = null, DateOnly? endDate = null, int page = 0, int pageSize = 10) =>
            Results.Ok(await s.ListAsync(await scope.FilterAsync(branchId, ct), animalId, cageId, statuses, startDate, endDate, page, pageSize, ct)));
        hosp.MapGet("/{id:guid}", async (Guid id, IHospitalizationService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        hosp.MapPost("/", async (CreateHospitalizationRequest r, IHospitalizationService s, CancellationToken ct) =>
            Results.Json(await s.CreateAsync(r, ct), statusCode: StatusCodes.Status201Created)).Validate<CreateHospitalizationRequest>();
        hosp.MapPatch("/{id:guid}", async (Guid id, UpdateHospitalizationRequest r, IHospitalizationService s, CancellationToken ct) =>
            Results.Ok(await s.PatchAsync(id, r, ct))).Validate<UpdateHospitalizationRequest>();
        hosp.MapPost("/{id:guid}/evolution-notes", async (Guid id, AddEvolutionNoteRequest r, IHospitalizationService s, CancellationToken ct) =>
            Results.Ok(await s.AddEvolutionNoteAsync(id, r, ct))).Validate<AddEvolutionNoteRequest>();
        hosp.MapPost("/{id:guid}/vitals", async (Guid id, CreateHospitalizationVitalSignRequest r, IHospitalizationService s, CancellationToken ct) =>
            Results.Ok(await s.AddVitalSignAsync(id, r, ct))).Validate<CreateHospitalizationVitalSignRequest>();
        hosp.MapPatch("/{hospitalizationId:guid}/treatment-schedules/{scheduleId:guid}", async (Guid hospitalizationId, Guid scheduleId,
                UpdateTreatmentScheduleRequest r, IHospitalizationService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateTreatmentScheduleAsync(hospitalizationId, scheduleId, r, ct))).Validate<UpdateTreatmentScheduleRequest>();
        hosp.MapPost("/{hospitalizationId:guid}/treatment-schedules", async (Guid hospitalizationId, CreateTreatmentScheduleRequest r,
                IHospitalizationService s, CancellationToken ct) => Results.Ok(await s.AddTreatmentScheduleAsync(hospitalizationId, r, ct)))
            .Validate<CreateTreatmentScheduleRequest>();

        // ---- Órdenes quirúrgicas ----
        var orders = app.MapGroup("/api/surgical-orders").WithTags("Surgery");
        orders.MapGet("/", async (ISurgicalOrderService s, IBranchScope scope, CancellationToken ct, int page = 0, int size = 10, SurgicalOrderStatus? status = null,
                Guid? animalId = null, Guid? branchId = null, Guid? recommendedServiceId = null) =>
            Results.Ok(await s.ListAsync(status, animalId, await scope.FilterAsync(branchId, ct), recommendedServiceId, page, size, ct)));
        orders.MapGet("/{id:guid}", async (Guid id, ISurgicalOrderService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        orders.MapPost("/", async (CreateSurgicalOrderRequest r, ISurgicalOrderService s, CancellationToken ct) =>
            Results.Ok(await s.CreateAsync(r, ct))).Validate<CreateSurgicalOrderRequest>();
        orders.MapPut("/{id:guid}", async (Guid id, UpdateSurgicalOrderRequest r, ISurgicalOrderService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateAsync(id, r, ct)));
        orders.MapDelete("/{id:guid}", async (Guid id, ISurgicalOrderService s, CancellationToken ct) =>
        {
            await s.DeleteAsync(id, ct);
            return Results.NoContent();
        });
        orders.MapGet("/pending/by-animal/{animalId:guid}", async (Guid animalId, ISurgicalOrderService s, CancellationToken ct) =>
            Results.Ok(await s.PendingByAnimalAsync(animalId, ct)));

        // ---- Reportes quirúrgicos ----
        var reports = app.MapGroup("/api/surgical-reports").WithTags("Surgery");
        reports.MapGet("/", async (ISurgicalReportService s, IBranchScope scope, CancellationToken ct, int page = 0, int size = 10,
                QueryList<SurgicalReportStatus>? statuses = null, Guid? branchId = null, Guid? animalId = null, Guid? attentionId = null,
                Guid? surgeonId = null, Guid? operatingRoomId = null, DateOnly? startDate = null, DateOnly? endDate = null) =>
            Results.Ok(await s.ListAsync(statuses, await scope.FilterAsync(branchId, ct), animalId, attentionId, surgeonId, operatingRoomId, startDate, endDate, page, size, ct)));
        reports.MapGet("/{id:guid}", async (Guid id, ISurgicalReportService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        reports.MapGet("/by-attention/{attentionId:guid}", async (Guid attentionId, ISurgicalReportService s, CancellationToken ct) =>
            Results.Ok(await s.GetOrCreateByAttentionAsync(attentionId, ct)));
        reports.MapPost("/", async (CreateSurgicalReportRequest r, ISurgicalReportService s, CancellationToken ct) =>
            Results.Ok(await s.CreateAsync(r, ct))).Validate<CreateSurgicalReportRequest>();
        reports.MapPatch("/{id:guid}", async (Guid id, UpdateSurgicalReportRequest r, ISurgicalReportService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateAsync(id, r, ct)));
        reports.MapPost("/{id:guid}/anesthetic-drugs", async (Guid id, AddSurgicalReportAnestheticDrugRequest r, ISurgicalReportService s,
            CancellationToken ct) => Results.Ok(await s.AddAnestheticDrugAsync(id, r, ct))).Validate<AddSurgicalReportAnestheticDrugRequest>();
        reports.MapPost("/{id:guid}/materials", async (Guid id, AddSurgicalReportMaterialRequest r, ISurgicalReportService s, CancellationToken ct) =>
            Results.Ok(await s.AddMaterialAsync(id, r, ct))).Validate<AddSurgicalReportMaterialRequest>();
        reports.MapPost("/{id:guid}/post-operative-indications", async (Guid id, AddSurgicalReportPostOperativeIndicationRequest r,
                ISurgicalReportService s, CancellationToken ct) => Results.Ok(await s.AddPostOperativeIndicationAsync(id, r, ct)))
            .Validate<AddSurgicalReportPostOperativeIndicationRequest>();

        // ---- Solicitudes de laboratorio ----
        var labs = app.MapGroup("/api/laboratory-requests").WithTags("Laboratory");
        labs.MapGet("/", async (ILaboratoryRequestService s, IBranchScope scope, CancellationToken ct, int page = 0, int size = 10,
                QueryList<LabRequestStatus>? statuses = null, Guid? branchId = null, Guid? animalId = null, Guid? laboratoryId = null,
                Guid? requestingEmployeeId = null, DateOnly? startDate = null, DateOnly? endDate = null) =>
            Results.Ok(await s.ListAsync(statuses, await scope.FilterAsync(branchId, ct), animalId, laboratoryId, requestingEmployeeId, startDate, endDate, page, size, ct)));
        labs.MapGet("/{id:guid}", async (Guid id, ILaboratoryRequestService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        labs.MapPost("/", async (CreateLaboratoryRequest r, ILaboratoryRequestService s, CancellationToken ct) =>
            Results.Ok(await s.CreateAsync(r, ct))).Validate<CreateLaboratoryRequest>();
        labs.MapPost("/items/{requestItemId:guid}/results", async (Guid requestItemId, AddResultValuesRequest r, ILaboratoryRequestService s,
            CancellationToken ct) => Results.Ok(await s.AddResultsAsync(requestItemId, r, ct))).Validate<AddResultValuesRequest>();
        labs.MapPatch("/{id:guid}/status", async (Guid id, UpdateLabRequestStatusRequest r, ILaboratoryRequestService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateStatusAsync(id, r.Status!.Value, ct))).Validate<UpdateLabRequestStatusRequest>();

        // ---- Peluquería ----
        var grooming = app.MapGroup("/api/grooming-sessions").WithTags("Grooming");
        grooming.MapGet("/", async (IGroomingSessionService s, IBranchScope scope, CancellationToken ct, int page = 0, int size = 10,
                QueryList<GroomingStatus>? statuses = null, Guid? branchId = null, Guid? animalId = null, Guid? attentionId = null,
                Guid? assignedProfessionalId = null, DateOnly? startDate = null, DateOnly? endDate = null) =>
            Results.Ok(await s.ListAsync(statuses, await scope.FilterAsync(branchId, ct), animalId, attentionId, assignedProfessionalId, startDate, endDate, page, size, ct)));
        grooming.MapGet("/{id:guid}", async (Guid id, IGroomingSessionService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        grooming.MapGet("/by-attention/{attentionId:guid}", async (Guid attentionId, IGroomingSessionService s, CancellationToken ct) =>
            Results.Ok(await s.GetOrCreateByAttentionAsync(attentionId, ct)));
        grooming.MapPost("/", async (CreateGroomingSessionRequest r, IGroomingSessionService s, CancellationToken ct) =>
            Results.Ok(await s.CreateAsync(r, ct))).Validate<CreateGroomingSessionRequest>();
        grooming.MapPatch("/{id:guid}", async (Guid id, UpdateGroomingSessionRequest r, IGroomingSessionService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateAsync(id, r, ct)));
        grooming.MapPost("/{id:guid}/materials", async (Guid id, AddGroomingMaterialRequest r, IGroomingSessionService s, CancellationToken ct) =>
            Results.Ok(await s.AddMaterialAsync(id, r, ct))).Validate<AddGroomingMaterialRequest>();

        // ---- Historia clínica, registros y recordatorios ----
        app.MapGet("/api/history/summary", async (Guid animalId, IMedicalRecordService s, CancellationToken ct) =>
            Results.Ok(await s.Last20Async(animalId, ct))).WithTags("History");

        var history = app.MapGroup("/api/history/clinical").WithTags("History");
        history.MapGet("/animals", async (IClinicalHistoryService s, CancellationToken ct, int page = 0, int size = 10, string? query = null,
                QueryList<string>? species = null, bool? active = null) =>
            Results.Ok(await s.SearchAnimalsAsync(query, species, active, page, size, ct)));
        history.MapGet("/animal", async (Guid animalId, IClinicalHistoryService s, CancellationToken ct, DateOnly? from = null, DateOnly? to = null) =>
            Results.Ok(await s.GetAnimalHistoryAsync(animalId, from, to, ct)));

        var reminders = app.MapGroup("/api/reminders").WithTags("Reminders");
        reminders.MapGet("/", async (IReminderService s, CancellationToken ct, int page = 0, int size = 10, string? query = null,
                QueryList<ReminderType>? types = null, QueryList<ReminderStatus>? statuses = null, DateOnly? dueFrom = null, DateOnly? dueTo = null,
                bool includeManual = true, bool includeAutomatic = true) =>
            Results.Ok(await s.ListAsync(new ReminderQueryFilters(query, types, statuses, dueFrom, dueTo, includeManual, includeAutomatic), page, size, ct)));
        reminders.MapPost("/", async (ReminderCreateRequest r, IReminderService s, CancellationToken ct) =>
            Results.Ok(await s.CreateAsync(r, ct))).Validate<ReminderCreateRequest>();
        reminders.MapDelete("/{id:guid}", async (Guid id, IReminderService s, CancellationToken ct) =>
        {
            await s.DeleteAsync(id, ct);
            return Results.NoContent();
        });
        reminders.MapPatch("/{id:guid}/status", async (Guid id, ReminderUpdateStatusRequest r, IReminderService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateStatusAsync(id, r.Status!.Value, ct))).Validate<ReminderUpdateStatusRequest>();
    }
}
