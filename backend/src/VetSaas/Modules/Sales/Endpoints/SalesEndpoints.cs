using VetSaas.Modules.Sales.Application;
using VetSaas.Modules.Sales.Domain;
using VetSaas.Shared.Infrastructure.Validation;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Modules.Sales.Endpoints;

public static class SalesEndpoints
{
    public static void MapSalesEndpoints(this IEndpointRouteBuilder app)
    {
        var sales = app.MapGroup("/api/sales").WithTags("Sales");

        sales.MapPost("/", async (CreateSaleRequest request, ISaleService s, IBranchScope scope, CancellationToken ct) =>
        {
            await scope.EnsureAsync(request.BranchId, ct);
            return Results.Ok(await s.CreateAsync(request, ct));
        }).Validate<CreateSaleRequest>();

        sales.MapPut("/{id:guid}", async (Guid id, UpdateSaleRequest request, ISaleService s, IBranchScope scope, CancellationToken ct) =>
        {
            await scope.EnsureAsync(request.BranchId, ct);
            return Results.Ok(await s.UpdateAsync(id, request, ct));
        }).Validate<UpdateSaleRequest>();

        sales.MapGet("/{id:guid}", async (Guid id, ISaleService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));

        sales.MapGet("/", async (ISaleService s, IBranchScope scope, CancellationToken ct, int page = 0, int size = 20, string? q = null,
                Guid? branchId = null, Guid? customerId = null, Guid? sellerId = null, SaleStatus? status = null,
                SalesDocumentType? documentType = null, string? documentNumber = null, DateTime? startDate = null,
                DateTime? endDate = null) =>
            Results.Ok(await s.ListAsync(new SaleListFilter(page, size, q, await scope.FilterAsync(branchId, ct), customerId, sellerId, status, documentType,
                documentNumber, startDate, endDate), ct)));

        sales.MapPost("/{id:guid}/void", async (Guid id, VoidSaleRequest request, ISaleService s, CancellationToken ct) =>
            Results.Ok(await s.VoidAsync(id, request, ct))).Validate<VoidSaleRequest>();

        sales.MapGet("/pending", async (ISaleService s, IBranchScope scope, CancellationToken ct, Guid? branchId = null) =>
            Results.Ok(await s.ListPendingAsync(await scope.FilterAsync(branchId, ct), ct)));

        sales.MapGet("/billable-items", async (ISaleService s, IBranchScope scope, CancellationToken ct, Guid? branchId = null, Guid? attentionId = null,
                Guid? patientId = null, string? q = null) =>
            Results.Ok(await s.ListBillableItemsAsync(await scope.FilterAsync(branchId, ct), attentionId, patientId, q, ct)));

        sales.MapPost("/{id:guid}/details", async (Guid id, SaleItemRequest request, ISaleService s, CancellationToken ct) =>
            Results.Ok(await s.AddDetailAsync(id, request, ct))).Validate<SaleItemRequest>();

        sales.MapPut("/{id:guid}/details/{detailId:guid}", async (Guid id, Guid detailId, SaleItemRequest request, ISaleService s,
            CancellationToken ct) => Results.Ok(await s.UpdateDetailAsync(id, detailId, request, ct))).Validate<SaleItemRequest>();

        sales.MapDelete("/{id:guid}/details/{detailId:guid}", async (Guid id, Guid detailId, ISaleService s, CancellationToken ct) =>
        {
            await s.DeleteDetailAsync(id, detailId, ct);
            return Results.NoContent();
        });

        sales.MapPost("/{id:guid}/payments", async (Guid id, SalePaymentRequest request, ISaleService s, CancellationToken ct) =>
            Results.Ok(await s.AddPaymentAsync(id, request, ct))).Validate<SalePaymentRequest>();

        sales.MapPut("/{id:guid}/payments/{paymentId:guid}", async (Guid id, Guid paymentId, SalePaymentRequest request,
            ISaleService s, CancellationToken ct) => Results.Ok(await s.UpdatePaymentAsync(id, paymentId, request, ct)))
            .Validate<SalePaymentRequest>();

        sales.MapDelete("/{id:guid}/payments/{paymentId:guid}", async (Guid id, Guid paymentId, ISaleService s, CancellationToken ct) =>
        {
            await s.DeletePaymentAsync(id, paymentId, ct);
            return Results.NoContent();
        });

        sales.MapPost("/{id:guid}/finalize", async (Guid id, FinalizeSaleRequest request, ISaleService s, CancellationToken ct) =>
            Results.Ok(await s.FinalizeAsync(id, request, ct))).Validate<FinalizeSaleRequest>();

        var cash = app.MapGroup("/api/cash-sessions").WithTags("Cashbox");

        cash.MapPost("/", async (OpenCashSessionRequest request, ICashSessionService s, IBranchScope scope, CancellationToken ct) =>
        {
            await scope.EnsureAsync(request.BranchId, ct);
            return Results.Ok(await s.OpenAsync(request, ct));
        }).Validate<OpenCashSessionRequest>();

        cash.MapGet("/active", async (Guid branchId, ICashSessionService s, IBranchScope scope, CancellationToken ct) =>
            Results.Ok(await s.GetActiveAsync(await scope.RequireAsync(branchId, ct), ct)));

        cash.MapGet("/{id:guid}", async (Guid id, ICashSessionService s, CancellationToken ct) => Results.Ok(await s.GetDetailAsync(id, ct)));

        cash.MapPost("/{id:guid}/movements", async (Guid id, RegisterCashMovementRequest request, ICashSessionService s,
            CancellationToken ct) => Results.Ok(await s.RegisterMovementAsync(id, request, ct))).Validate<RegisterCashMovementRequest>();

        cash.MapPost("/{id:guid}/close", async (Guid id, CloseCashSessionRequest request, ICashSessionService s, CancellationToken ct) =>
            Results.Ok(await s.CloseAsync(id, request, ct))).Validate<CloseCashSessionRequest>();

        cash.MapGet("/history", async (ICashSessionService s, IBranchScope scope, CancellationToken ct, Guid? branchId = null, Guid? cashierId = null,
                DateTime? startDate = null, DateTime? endDate = null, int page = 0, int size = 20) =>
            Results.Ok(await s.HistoryAsync(await scope.FilterAsync(branchId, ct), cashierId, startDate, endDate, page, size, ct)));
    }
}
