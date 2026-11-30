using VetSaas.Modules.Billing.Application;
using VetSaas.Modules.Users.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Modules.Billing.Endpoints;

/// <summary>
/// Endpoints de planes y suscripciones para la clínica autenticada.
/// Están permitidos incluso cuando la clínica está vencida o cancelada (<see cref="TenantMiddleware"/>).
/// </summary>
public static class BillingEndpoints
{
    public static void MapBillingEndpoints(this WebApplication app)
    {
        // ---- Planes y cotización (clínica autenticada) ----
        RouteGroupBuilder plans = app.MapGroup("/api/plans").WithTags("Billing");

        plans.MapGet("/", async (IPlanService planService, IAddonService addonService, CancellationToken ct) =>
        {
            List<PlanDto> activePlans = await planService.ListPublicAsync(ct);
            List<AddonDto> activeAddons = await addonService.ListPublicAsync(ct);
            return Results.Ok(new PlansCatalogResponse(activePlans.FirstOrDefault(), activePlans, activeAddons));
        });

        plans.MapGet("/addons", async (IAddonService addonService, CancellationToken ct) =>
            Results.Ok(await addonService.ListPublicAsync(ct)));

        plans.MapPost("/quote", async (QuoteRequestDto request, IAddonService addonService, CancellationToken ct) =>
            Results.Ok(await addonService.QuoteAsync(request, ct)));

        // ---- Suscripción de la clínica ----
        RouteGroupBuilder subs = app.MapGroup("/api/subscriptions").WithTags("Billing");

        subs.MapGet("/current", async (ITenantContext tenant, IPlanLimitService limits, CancellationToken ct) =>
            Results.Ok(await limits.GetTenantSubscriptionAsync(RequireTenantId(tenant), ct)));

        subs.MapGet("/payments", async (ITenantContext tenant, ISubscriptionBillingService billing, CancellationToken ct) =>
            Results.Ok(await billing.ListTenantPaymentsAsync(RequireTenantId(tenant), ct)))
            .RequireRoles(RoleName.ROLE_ADMIN);

        subs.MapPost("/checkout", async (CheckoutRequest request, ITenantContext tenant, ICurrentUser user,
                ISubscriptionBillingService billing, CancellationToken ct) =>
            Results.Ok(await billing.CheckoutAsync(RequireTenantId(tenant), ActorLabel(tenant, user), request, ct)))
            .RequireRoles(RoleName.ROLE_ADMIN);

        subs.MapPost("/addons", async (ChangeAddonsRequest request, ITenantContext tenant, ICurrentUser user,
                ISubscriptionBillingService billing, CancellationToken ct) =>
            Results.Ok(await billing.ChangeAddonsAsync(RequireTenantId(tenant), ActorLabel(tenant, user), request, ct)))
            .RequireRoles(RoleName.ROLE_ADMIN);

        subs.MapPost("/cancel", async (ITenantContext tenant, ICurrentUser user,
                ISubscriptionBillingService billing, CancellationToken ct) =>
        {
            await billing.CancelAsync(RequireTenantId(tenant), ActorLabel(tenant, user), ct);
            return Results.Ok(new MessageResponse("Tu suscripción se cancelará al final del período."));
        }).RequireRoles(RoleName.ROLE_ADMIN);

        subs.MapPost("/resume", async (ITenantContext tenant, ICurrentUser user,
                ISubscriptionBillingService billing, CancellationToken ct) =>
        {
            await billing.ResumeAsync(RequireTenantId(tenant), ActorLabel(tenant, user), ct);
            return Results.Ok(new MessageResponse("Cancelación revertida."));
        }).RequireRoles(RoleName.ROLE_ADMIN);
    }

    private static Guid RequireTenantId(ITenantContext tenant) =>
        tenant.Current?.Id ?? throw new UnauthorizedException("No se pudo identificar la empresa de la sesión");

    private static string ActorLabel(ITenantContext tenant, ICurrentUser user) =>
        $"{user.Username ?? "admin"}@{tenant.Current?.Slug ?? "clinic"}";
}
