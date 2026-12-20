using VetSaas.Modules.Inventory.Application;
using VetSaas.Modules.Inventory.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Http;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Validation;

namespace VetSaas.Modules.Inventory.Endpoints;

public static class InventoryEndpoints
{
    public static void MapInventoryEndpoints(this IEndpointRouteBuilder app)
    {
        // ---- Categorías ----
        var categories = app.MapGroup("/api/products/categories").WithTags("Inventory");

        categories.MapGet("/", async (ICategoryProductService s, CancellationToken ct) => Results.Ok(await s.GetAllAsync(ct)));

        categories.MapGet("/get", async (Guid id, ICategoryProductService s, CancellationToken ct) =>
            await s.GetByIdAsync(id, ct) is { } category ? Results.Ok(category) : Results.NotFound());

        categories.MapPost("/", async (CategoryProductRequest request, ICategoryProductService s, CancellationToken ct) =>
            Results.Ok(await s.SaveAsync(request, ct))).Validate<CategoryProductRequest>();

        categories.MapPut("/update-name", async (Guid id, string name, ICategoryProductService s, CancellationToken ct) =>
            await s.UpdateNameAsync(id, name, ct) is { } category ? Results.Ok(category) : Results.NotFound());

        categories.MapDelete("/soft", async (Guid id, ICategoryProductService s, CancellationToken ct) =>
            await s.SetActiveAsync(id, false, ct) ? Results.NoContent() : Results.NotFound());

        categories.MapDelete("/hard", async (Guid id, ICategoryProductService s, CancellationToken ct) =>
            await s.HardDeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound());

        categories.MapPut("/restore", async (Guid id, ICategoryProductService s, CancellationToken ct) =>
            await s.SetActiveAsync(id, true, ct) ? Results.Ok() : Results.NotFound());

        // ---- Productos ----
        var products = app.MapGroup("/api/products").WithTags("Inventory");

        products.MapPost("/create", async (ProductCreateRequest request, IProductService s, IBranchScope scope, CancellationToken ct) =>
        {
            await scope.EnsureAsync((request.BranchIds ?? []).Select(id => (Guid?)id), ct);
            return Results.Ok(await s.CreateAsync(request, ct));
        }).Validate<ProductCreateRequest>();

        // Existencias solo de las sucursales del usuario (un producto que no está en ninguna de ellas responde 404: BranchRecords).
        products.MapGet("/get", async (Guid id, IProductService s, IBranchScope scope, CancellationToken ct) =>
            Results.Ok(await s.GetAsync(id, await scope.ReferenceAsync(null, ct), ct)));

        products.MapPost("/by-ids", async (List<Guid> ids, IProductService s, IBranchScope scope, CancellationToken ct) =>
            Results.Ok(await s.GetManyAsync(ids, await scope.ReferenceAsync(null, ct), ct)));

        products.MapGet("/", async (IProductService s, IBranchScope scope, CancellationToken ct, int page = 0, int size = 10, string? q = null,
                Guid? categoryId = null, Guid? branchId = null, bool? active = null, string? presentation = null,
                ProductUnitType? unitType = null, string? route = null, bool? hasSaleModes = null,
                bool? availableOnly = null, bool? minStockAlertOnly = null) =>
            Results.Ok(await s.ListAsync(new ProductListFilter(page, size, q, categoryId, await scope.FilterAsync(branchId, ct), active, presentation, unitType,
                route, hasSaleModes, availableOnly, minStockAlertOnly), ct)));

        // Selector de productos (catálogo de referencia): sin sucursal, los activos en las sucursales del usuario.
        products.MapGet("/quick-search", async (string name, IProductService s, IBranchScope scope, CancellationToken ct,
                Guid? branchId = null) =>
            Results.Ok(await s.QuickSearchAsync(name, await scope.ReferenceAsync(branchId, ct), ct)));

        products.MapPut("/update", async (ProductUpdateRequest request, IProductService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateAsync(request, ct)))
            .Validate<ProductUpdateRequest>();

        products.MapDelete("/soft-delete", async (Guid id, IProductService s, IBranchScope scope, CancellationToken ct,
            Guid? branchId = null) =>
        {
            await s.SoftDeleteAsync(id, await scope.FilterAsync(branchId, ct), ct);
            return Results.Ok(new MessageResponse("Producto desavilitado correctamente"));
        });

        products.MapDelete("/hard-delete", async (Guid id, IProductService s, CancellationToken ct) =>
        {
            await s.HardDeleteAsync(id, ct);
            return Results.Ok(new MessageResponse("Producto eliminado permanentemente"));
        });

        products.MapPut("/restore", async (Guid id, IProductService s, IBranchScope scope, CancellationToken ct, Guid? branchId = null) =>
            Results.Ok(await s.RestoreAsync(id, await scope.FilterAsync(branchId, ct), ct)));

        // ---- Proveedores ----
        var suppliers = app.MapGroup("/api/suppliers").WithTags("Inventory");

        suppliers.MapPost("/create", async (SupplierCreateRequest request, ISupplierService s, CancellationToken ct) =>
            Results.Ok(await s.CreateAsync(request, ct)))
            .Validate<SupplierCreateRequest>();

        suppliers.MapGet("/get", async (Guid id, ISupplierService s, CancellationToken ct) => Results.Ok(await s.GetAsync(id, ct)));

        suppliers.MapGet("/", async (ISupplierService s, CancellationToken ct, int page = 0, int size = 10, bool? active = null,
                string? supplierType = null, string? q = null) =>
            Results.Ok(await s.ListAsync(page, size, active, supplierType, q, ct)));

        suppliers.MapGet("/quick-search", async (string query, ISupplierService s, CancellationToken ct) =>
            Results.Ok(await s.QuickSearchAsync(query, ct)));

        suppliers.MapPut("/update", async (SupplierUpdateRequest request, ISupplierService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateAsync(request, ct)))
            .Validate<SupplierUpdateRequest>();

        suppliers.MapDelete("/soft-delete", async (Guid id, ISupplierService s, CancellationToken ct) =>
        {
            await s.SetActiveAsync(id, false, ct);
            return Results.Ok(new MessageResponse("Proveedor desactivado correctamente"));
        });

        suppliers.MapDelete("/hard-delete", async (Guid id, ISupplierService s, CancellationToken ct) =>
        {
            await s.HardDeleteAsync(id, ct);
            return Results.Ok(new MessageResponse("Proveedor eliminado permanentemente"));
        });

        suppliers.MapPut("/restore", async (Guid id, ISupplierService s, CancellationToken ct) =>
            Results.Ok(await s.SetActiveAsync(id, true, ct)));

        // ---- Movimientos y kardex ----
        var movements = app.MapGroup("/api/inventory-movements").WithTags("Inventory");

        movements.MapPost("/purchase", async (PurchaseCreateRequest request, ICurrentUser user, IBranchScope scope,
            IInventoryMovementService s, CancellationToken ct) =>
        {
            await scope.EnsureAsync(request.BranchId, ct);
            return Results.Ok(await s.CreatePurchaseAsync(request, user.RequireEmployeeId(), ct));
        }).Validate<PurchaseCreateRequest>();

        // Origen y destino deben ser sucursales del usuario (regla única de alcance; el administrador las tiene todas).
        movements.MapPost("/transfer", async (TransferCreateRequest request, ICurrentUser user, IBranchScope scope,
            IInventoryMovementService s, CancellationToken ct) =>
        {
            await scope.EnsureAsync([request.SourceBranchId, request.TargetBranchId], ct);
            return Results.Ok(await s.CreateTransferAsync(request, user.RequireEmployeeId(), ct));
        }).Validate<TransferCreateRequest>();

        movements.MapPost("/adjustment", async (AdjustmentCreateRequest request, ICurrentUser user, IBranchScope scope,
            IInventoryMovementService s, CancellationToken ct) =>
        {
            await scope.EnsureAsync(request.BranchId, ct);
            return Results.Ok(await s.CreateAdjustmentAsync(request, user.RequireEmployeeId(), ct));
        }).Validate<AdjustmentCreateRequest>();

        movements.MapGet("/", async (IInventoryMovementService s, IBranchScope scope, CancellationToken ct, int page = 0, int size = 10,
                Guid? branchId = null, QueryList<InventoryMovementType>? types = null, DateOnly? startDate = null, DateOnly? endDate = null) =>
            Results.Ok(await s.ListAsync(page, size, await scope.FilterAsync(branchId, ct), types, startDate, endDate, ct)));

        movements.MapGet("/{id:guid}", async (Guid id, IInventoryMovementService s, CancellationToken ct) =>
            Results.Ok(await s.GetAsync(id, ct)));

        movements.MapGet("/kardex-history", async (Guid productId, IInventoryMovementService s, IBranchScope scope, CancellationToken ct,
                int page = 0, int size = 10, Guid? branchId = null, Guid? batchId = null, DateOnly? startDate = null,
                DateOnly? endDate = null) =>
            Results.Ok(await s.GetKardexHistoryAsync(page, size, productId, await scope.FilterAsync(branchId, ct), batchId, startDate, endDate, ct)));

        movements.MapGet("/batches/search", async (Guid productId, string query, IInventoryMovementService s, CancellationToken ct) =>
            Results.Ok(await s.SearchBatchesAsync(productId, query, ct)));
    }
}
