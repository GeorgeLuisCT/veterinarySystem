using VetSaas.Modules.Clinic.Application;
using VetSaas.Modules.Clinic.Domain;
using VetSaas.Shared.Infrastructure.Http;
using VetSaas.Shared.Infrastructure.Validation;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Modules.Clinic.Endpoints;

public static class CareEndpoints
{
    public static void MapClinicCareEndpoints(this IEndpointRouteBuilder app)
    {
        // ---- Citas ----
        var appointments = app.MapGroup("/api/appointments").WithTags("Appointments");

        appointments.MapGet("/", async (IAppointmentService s, IBranchScope scope, CancellationToken ct, AppointmentType? type = null,
                AppointmentStatus? status = null, DateOnly? startDate = null, DateOnly? endDate = null, Guid? assignedEmployeeId = null,
                Guid? branchId = null) =>
            Results.Ok(await s.ListAsync(type, status, startDate, endDate, assignedEmployeeId, await scope.FilterAsync(branchId, ct), ct)));
        appointments.MapGet("/{id:guid}", async (Guid id, IAppointmentService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        appointments.MapPost("/clinical", async (CreateClinicalAppointmentRequest r, IAppointmentService s, IBranchScope scope,
            CancellationToken ct) =>
        {
            await scope.EnsureAsync(r.BranchId, ct);
            return Results.Ok(await s.CreateClinicalAsync(r, ct));
        }).Validate<CreateClinicalAppointmentRequest>();
        appointments.MapPost("/grooming", async (CreateGroomingAppointmentRequest r, IAppointmentService s, IBranchScope scope,
            CancellationToken ct) =>
        {
            await scope.EnsureAsync(r.BranchId, ct);
            return Results.Ok(await s.CreateGroomingAsync(r, ct));
        }).Validate<CreateGroomingAppointmentRequest>();
        appointments.MapPost("/surgical", async (CreateSurgicalAppointmentRequest r, IAppointmentService s, IBranchScope scope,
            CancellationToken ct) =>
        {
            await scope.EnsureAsync(r.BranchId, ct);
            return Results.Ok(await s.CreateSurgicalAsync(r, ct));
        }).Validate<CreateSurgicalAppointmentRequest>();
        appointments.MapPatch("/{id:guid}/reschedule", async (Guid id, RescheduleAppointmentRequest r, IAppointmentService s, CancellationToken ct) =>
            Results.Ok(await s.RescheduleAsync(id, r, ct))).Validate<RescheduleAppointmentRequest>();
        appointments.MapPatch("/{id:guid}/status", async (Guid id, UpdateAppointmentStatusRequest r, IAppointmentService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateStatusAsync(id, r.Status!.Value, ct))).Validate<UpdateAppointmentStatusRequest>();
        appointments.MapPatch("/{id:guid}/assign-employee", async (Guid id, AssignAppointmentEmployeeRequest r, IAppointmentService s, CancellationToken ct) =>
            Results.Ok(await s.AssignEmployeeAsync(id, r.EmployeeId!.Value, ct))).Validate<AssignAppointmentEmployeeRequest>();
        appointments.MapDelete("/{id:guid}", async (Guid id, IAppointmentService s, CancellationToken ct) =>
        {
            await s.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        // ---- Recepción ----
        var attentions = app.MapGroup("/api/attentions").WithTags("Attentions");

        attentions.MapGet("/", async (IAttentionService s, IBranchScope scope, CancellationToken ct, int page = 0, int size = 10, AttentionType? type = null,
                AttentionsStatus? status = null, Guid? branchId = null, Guid? animalId = null, bool? emergency = null, Guid? appointmentId = null,
                Guid? clinicalServiceId = null, DateOnly? startDate = null, DateOnly? endDate = null) =>
            Results.Ok(await s.ListAsync(type, status, await scope.FilterAsync(branchId, ct), animalId, emergency, appointmentId, clinicalServiceId, startDate, endDate, page, size, ct)));
        attentions.MapGet("/{id:guid}", async (Guid id, IAttentionService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        attentions.MapPost("/", async (CreateAttentionRequest r, IAttentionService s, IBranchScope scope, CancellationToken ct) =>
        {
            await scope.EnsureAsync(r.BranchId, ct);
            return Results.Ok(await s.CreateAsync(r, ct));
        }).Validate<CreateAttentionRequest>();
        attentions.MapPost("/from-appointment", async (CreateAttentionFromAppointmentRequest r, IAttentionService s, CancellationToken ct) =>
            Results.Ok(await s.CreateFromAppointmentAsync(r, ct))).Validate<CreateAttentionFromAppointmentRequest>();
        attentions.MapPatch("/{id:guid}/status", async (Guid id, UpdateAttentionStatusRequest r, IAttentionService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateStatusAsync(id, r.Status!.Value, ct))).Validate<UpdateAttentionStatusRequest>();
        attentions.MapPatch("/{id:guid}/attending-employee", async (Guid id, UpdateAttentionAttendingEmployeeRequest r, IAttentionService s,
            CancellationToken ct) => Results.Ok(await s.UpdateAttendingEmployeeAsync(id, r.AttendingEmployeeId!.Value, ct)))
            .Validate<UpdateAttentionAttendingEmployeeRequest>();
        attentions.MapDelete("/{id:guid}", async (Guid id, IAttentionService s, CancellationToken ct) =>
        {
            await s.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        // ---- Atención clínica ----
        var clinical = app.MapGroup("/api/clinical-attentions").WithTags("Clinical attentions");

        clinical.MapGet("/", async (IClinicalAttentionService s, IBranchScope scope, CancellationToken ct, int page = 0, int size = 10,
                QueryList<ClinicalAttentionStatus>? statuses = null, Guid? branchId = null, Guid? animalId = null, Guid? attentionId = null,
                Guid? attendingEmployeeId = null, DateOnly? startDate = null, DateOnly? endDate = null) =>
            Results.Ok(await s.ListAsync(statuses, await scope.FilterAsync(branchId, ct), animalId, attentionId, attendingEmployeeId, startDate, endDate, page, size, ct)));
        clinical.MapGet("/{id:guid}", async (Guid id, IClinicalAttentionService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));
        clinical.MapPost("/", async (CreateClinicalAttentionRequest r, IClinicalAttentionService s, CancellationToken ct) =>
            Results.Ok(await s.CreateAsync(r, ct))).Validate<CreateClinicalAttentionRequest>();
        clinical.MapGet("/by-attention/{attentionId:guid}", async (Guid attentionId, IClinicalAttentionService s, CancellationToken ct) =>
            Results.Ok(await s.GetOrCreateByAttentionAsync(attentionId, ct)));
        clinical.MapPatch("/{id:guid}", async (Guid id, UpdateClinicalAttentionRequest r, IClinicalAttentionService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateAsync(id, r, ct)));
        clinical.MapPost("/{id:guid}/medication-administrations", async (Guid id, AddClinicalAttentionMedicationRequest r, IClinicalAttentionService s,
            CancellationToken ct) => Results.Ok(await s.RegisterMedicationAsync(id, r, ct))).Validate<AddClinicalAttentionMedicationRequest>();
        clinical.MapPost("/{id:guid}/service-items", async (Guid id, AddClinicalAttentionServiceItemRequest r, IClinicalAttentionService s,
            CancellationToken ct) => Results.Ok(await s.AddServiceItemAsync(id, r, ct))).Validate<AddClinicalAttentionServiceItemRequest>();
        clinical.MapPost("/{id:guid}/surgical-orders", async (Guid id, AddClinicalAttentionSurgicalOrderRequest r, IClinicalAttentionService s,
            CancellationToken ct) => Results.Ok(await s.AddSurgicalOrderAsync(id, r, ct))).Validate<AddClinicalAttentionSurgicalOrderRequest>();
        clinical.MapPost("/{id:guid}/laboratory-requests", async (Guid id, AddClinicalAttentionLaboratoryRequest r, IClinicalAttentionService s,
            CancellationToken ct) => Results.Ok(await s.AddLaboratoryRequestAsync(id, r, ct))).Validate<AddClinicalAttentionLaboratoryRequest>();
        clinical.MapGet("/active/grouped", async (IClinicalAttentionService s, CancellationToken ct, Guid? attendingEmployeeId = null) =>
            Results.Ok(await s.ListActiveGroupedAsync(attendingEmployeeId, ct)));
    }
}
