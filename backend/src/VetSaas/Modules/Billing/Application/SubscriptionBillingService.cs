using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Billing.Domain;
using VetSaas.Modules.Platform.Application;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Modules.Billing.Application;

public interface ISubscriptionBillingService
{
    Task<PaymentDto> CheckoutAsync(Guid tenantId, string actor, CheckoutRequest request, CancellationToken ct = default);
    Task<ChangeAddonsResponse> ChangeAddonsAsync(Guid tenantId, string actor, ChangeAddonsRequest request, CancellationToken ct = default);
    Task CancelAsync(Guid tenantId, string actor, CancellationToken ct = default);
    Task ResumeAsync(Guid tenantId, string actor, CancellationToken ct = default);
    Task<List<PaymentDto>> ListTenantPaymentsAsync(Guid tenantId, CancellationToken ct = default);
    Task<PaymentDto> ActivateManualAsync(Guid tenantId, ManualActivationRequest request, CancellationToken ct = default);
    Task<PaymentDto> RefundAsync(Guid paymentId, CancellationToken ct = default);
    Task<PagedResponse<PaymentDto>> ListAllPaymentsAsync(string? search, string? status, Guid? tenantId,
        int page, int pageSize, CancellationToken ct = default);
}

public interface IAdminSubscriptionService
{
    Task<List<SubscriptionDto>> HistoryAsync(Guid tenantId, CancellationToken ct = default);
    Task<TenantSubscriptionResponse> SetAddonsAsync(Guid tenantId, SetTenantAddonsRequest request, CancellationToken ct = default);
}

/// <summary>
/// Facturación de suscripciones y cobros SIMULADOS (sin pasarela real).
/// Nunca guarda el número de tarjeta completo, solo los últimos 4 dígitos.
/// Tarjetas de prueba: 4242424242424242 aprueba, 4000000000000002 rechaza, 4000000000009995 rechaza por fondos,
/// cualquier otra con Luhn válido aprueba. Flag Billing:SimulatedPayments=false responde 501.
/// </summary>
public sealed class SubscriptionBillingService : ISubscriptionBillingService
{
    private readonly PlatformDbContext _db;
    private readonly IPlanLimitService _limits;
    private readonly ITenantRegistry _registry;
    private readonly IEntitlementService _entitlements;
    private readonly IPlatformAuditService _audit;
    private readonly IConfiguration _config;

    public SubscriptionBillingService(
        PlatformDbContext db,
        IPlanLimitService limits,
        ITenantRegistry registry,
        IEntitlementService entitlements,
        IPlatformAuditService audit,
        IConfiguration config)
    {
        _db = db;
        _limits = limits;
        _registry = registry;
        _entitlements = entitlements;
        _audit = audit;
        _config = config;
    }

    // ---- Clínica (ROLE_ADMIN) ----

    public async Task<PaymentDto> CheckoutAsync(Guid tenantId, string actor, CheckoutRequest request, CancellationToken ct = default)
    {
        EnsureSimulationEnabled();
        Tenant tenant = await LoadForPaymentAsync(tenantId, ct);
        Plan plan = await AddonService.FindPlanAsync(_db, request.PlanCode, ct: ct);
        BillingCycle cycle = ParseCycle(request.Cycle);

        (QuoteDto quote, List<AddonSelectionDto> selection) = await QuoteForTenantAsync(tenantId, plan, request.Addons, cycle, ct);
        await _limits.AssertUsageFitsAsync(tenantId, plan, selection, ct);

        (string last4, string? decline) = ValidateAndChargeCard(request.CardNumber);
        SubscriptionPayment payment = NewPayment(
            tenant, plan, cycle, "subscription", quote.PeriodTotal, "simulated_card", actor,
            $"Plan {plan.Name}{AddonsSuffix(quote)} · {(cycle == BillingCycle.Yearly ? "anual" : "mensual")}");
        payment.CardLast4 = last4;

        if (decline is not null)
            return await RecordDeclineAndThrowAsync(payment, decline, ct);

        await ActivateSubscriptionAsync(tenant, plan, cycle, quote, selection, payment, "checkout", ct);

        await _audit.LogAsAsync(null, actor, "subscription.checkout", "tenant", tenantId.ToString(), tenantId,
            $"Suscripción {plan.Code} ({cycle}) pagada en «{tenant.Name}» ({payment.Currency} {payment.Amount:0.00})",
            new { plan = plan.Code, cycle = cycle.ToString(), payment.Amount, addons = selection, payment.InvoiceNumber }, ct);

        return MapPayment(payment, tenant.Name);
    }

    public async Task<ChangeAddonsResponse> ChangeAddonsAsync(Guid tenantId, string actor, ChangeAddonsRequest request,
        CancellationToken ct = default)
    {
        Tenant tenant = await LoadForPaymentAsync(tenantId, ct);
        Subscription sub = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Status == SubscriptionStatus.ACTIVE, ct)
            ?? throw new BusinessRuleException("Activa tu plan antes de cambiar los módulos (en la prueba gratis ya tienes todos).");

        Plan plan = await AddonService.FindPlanAsync(_db, tenant.PlanCode, allowInactive: true, ct: ct);
        List<TenantAddon> owned = await _db.TenantAddons.Where(a => a.TenantId == tenantId).ToListAsync(ct);
        (QuoteDto target, List<AddonSelectionDto> wanted) = await QuoteForTenantAsync(tenantId, plan, request.Addons, sub.Cycle, ct);

        await _limits.AssertUsageFitsAsync(tenantId, plan, wanted, ct);

        Dictionary<string, int> current = owned.Where(o => o.Quantity > 0).ToDictionary(o => o.AddonCode, o => o.Quantity);
        Dictionary<string, int> desired = wanted.ToDictionary(w => w.Code, w => w.Quantity);

        // Lo que sube o se agrega aplica ya (prorrateado); lo que baja o se quita rige al fin del período pagado.
        List<AddonSelectionDto> nowSelection = current.Keys.Union(desired.Keys)
            .Select(code => new AddonSelectionDto(code, Math.Max(current.GetValueOrDefault(code), desired.GetValueOrDefault(code))))
            .Where(x => x.Quantity > 0)
            .ToList();

        List<Addon> catalog = await _db.Addons.AsNoTracking().ToListAsync(ct);
        HashSet<string> keep = owned.Select(o => o.AddonCode).ToHashSet();

        QuoteDto before = PricingCalculator.Quote(plan, catalog,
            current.Select(kv => new AddonSelectionDto(kv.Key, kv.Value)), sub.Cycle, keep).Quote;
        QuoteDto afterNow = PricingCalculator.Quote(plan, catalog, nowSelection, sub.Cycle, keep).Quote;

        DateTime now = PlatformTime.UtcNow();
        DateTime periodStart = sub.Cycle == BillingCycle.Yearly
            ? sub.CurrentPeriodEnd.AddYears(-1)
            : sub.CurrentPeriodEnd.AddMonths(-1);
        decimal charge = PricingCalculator.Prorate(before.PeriodTotal, afterNow.PeriodTotal, periodStart, sub.CurrentPeriodEnd, now);

        SubscriptionPayment? payment = null;
        if (charge > 0)
        {
            EnsureSimulationEnabled();
            (string last4, string? decline) = ValidateAndChargeCard(request.CardNumber ?? "");
            payment = NewPayment(tenant, plan, sub.Cycle, "addons", charge, "simulated_card", actor,
                "Módulos agregados (prorrateado hasta el fin del período)");
            payment.SubscriptionId = sub.Id;
            payment.CardLast4 = last4;

            if (decline is not null)
                await RecordDeclineAndThrowAsync(payment, decline, ct);
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        foreach (string code in current.Keys.Union(desired.Keys))
        {
            int have = current.GetValueOrDefault(code);
            int want = desired.GetValueOrDefault(code);
            TenantAddon? row = owned.FirstOrDefault(o => o.AddonCode == code);
            if (row is null)
            {
                row = new TenantAddon
                {
                    TenantId = tenantId,
                    AddonCode = code,
                    Source = "change",
                    StartedAt = now,
                    UpdatedAt = now,
                };
                _db.TenantAddons.Add(row);
            }

            if (want >= have)
            {
                row.Quantity = want;
                row.PendingQuantity = null;
            }
            else
            {
                row.PendingQuantity = want;
            }
            row.UpdatedAt = now;
        }

        // Precio y detalle de la próxima renovación: la selección final con bajas ya reflejadas.
        sub.Price = target.PeriodTotal;
        sub.Items = ToItems(target);

        if (payment is not null)
        {
            await MarkPaidAsync(payment, ct);
            _db.SubscriptionPayments.Add(payment);
        }

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync();

        _registry.Invalidate(tenant.Slug);
        _entitlements.Invalidate(tenantId);

        await _audit.LogAsAsync(null, actor, "subscription.change_addons", "tenant", tenantId.ToString(), tenantId,
            $"Módulos de «{tenant.Name}» actualizados (cobro inmediato {plan.Currency} {charge:0.00})",
            new { before = current, after = desired, charge, invoiceNumber = payment?.InvoiceNumber }, ct);

        bool hasPending = desired.Any(d => d.Value < current.GetValueOrDefault(d.Key))
            || current.Keys.Any(k => !desired.ContainsKey(k));
        string message = (charge > 0
                ? $"Cambios aplicados. Se cobró {plan.Currency} {charge:0.00} por los días restantes del período."
                : "Cambios guardados.")
            + (hasPending ? " Lo que quitaste o redujiste sigue activo hasta el fin del período." : "");

        List<TenantAddonDto> updatedAddons = (await _limits.GetTenantSubscriptionAsync(tenantId, ct)).Addons;
        return new ChangeAddonsResponse(payment is null ? null : MapPayment(payment, tenant.Name), charge, updatedAddons, message);
    }

    public async Task CancelAsync(Guid tenantId, string actor, CancellationToken ct = default)
    {
        Tenant tenant = await LoadForPaymentAsync(tenantId, ct);
        Subscription sub = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Status == SubscriptionStatus.ACTIVE, ct)
            ?? throw new BusinessRuleException("No tienes una suscripción activa.");

        sub.CancelAtPeriodEnd = true;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsAsync(null, actor, "subscription.cancel", "tenant", tenantId.ToString(), tenantId,
            $"Suscripción de «{tenant.Name}» programada para cancelar al fin del período ({sub.CurrentPeriodEnd:yyyy-MM-dd})",
            new { subscriptionId = sub.Id, sub.CurrentPeriodEnd }, ct);
    }

    public async Task ResumeAsync(Guid tenantId, string actor, CancellationToken ct = default)
    {
        Tenant tenant = await LoadForPaymentAsync(tenantId, ct);
        Subscription sub = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Status == SubscriptionStatus.ACTIVE, ct)
            ?? throw new BusinessRuleException("No tienes una suscripción activa.");

        sub.CancelAtPeriodEnd = false;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsAsync(null, actor, "subscription.resume", "tenant", tenantId.ToString(), tenantId,
            $"Cancelación de suscripción de «{tenant.Name}» revertida",
            new { subscriptionId = sub.Id }, ct);
    }

    public async Task<List<PaymentDto>> ListTenantPaymentsAsync(Guid tenantId, CancellationToken ct = default) =>
        (await _db.SubscriptionPayments.AsNoTracking()
            .Where(p => p.TenantId == tenantId)
            .OrderByDescending(p => p.CreatedAt)
            .Take(100)
            .ToListAsync(ct))
        .Select(p => MapPayment(p, null))
        .ToList();

    // ---- Superadmin (OWNER) ----

    public async Task<PaymentDto> ActivateManualAsync(Guid tenantId, ManualActivationRequest request, CancellationToken ct = default)
    {
        Tenant tenant = await LoadForPaymentAsync(tenantId, ct);
        Plan plan = await AddonService.FindPlanAsync(_db, request.PlanCode ?? tenant.PlanCode, allowInactive: true, ct: ct);
        BillingCycle cycle = ParseCycle(request.Cycle);

        // Si no se envían módulos explícitos, se renueva lo actual con las bajas programadas ya aplicadas.
        List<AddonSelectionDto> requested = request.Addons ?? (await _db.TenantAddons.AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .ToListAsync(ct))
            .Select(a => new AddonSelectionDto(a.AddonCode, a.PendingQuantity ?? a.Quantity))
            .ToList();

        (QuoteDto quote, List<AddonSelectionDto> selection) = await QuoteForTenantAsync(tenantId, plan, requested, cycle, ct);
        decimal amount = request.Amount ?? quote.PeriodTotal;
        if (amount < 0)
            throw new BadRequestException("El monto no puede ser negativo.");

        await _limits.AssertUsageFitsAsync(tenantId, plan, selection, ct);

        SubscriptionPayment payment = NewPayment(
            tenant, plan, cycle, "manual", amount, "manual", null,
            string.IsNullOrWhiteSpace(request.Note) ? "Pago registrado manualmente" : request.Note.Trim());
        if (!string.IsNullOrWhiteSpace(request.Reference))
            payment.Reference = request.Reference.Trim();

        await ActivateSubscriptionAsync(tenant, plan, cycle, quote, selection, payment, "admin_manual", ct);

        await _audit.LogAsync("subscription.manual_activation", "tenant", tenantId.ToString(), tenantId,
            $"Plan {plan.Code} activado manualmente en «{tenant.Name}» ({payment.Currency} {amount:0.00})",
            new { plan = plan.Code, cycle = cycle.ToString(), amount, addons = selection, payment.Reference, payment.InvoiceNumber }, ct);

        return MapPayment(payment, tenant.Name);
    }

    public async Task<PaymentDto> RefundAsync(Guid paymentId, CancellationToken ct = default)
    {
        SubscriptionPayment payment = await _db.SubscriptionPayments.FirstOrDefaultAsync(p => p.Id == paymentId, ct)
            ?? throw new NotFoundException("Pago no encontrado");
        if (payment.Status != PaymentStatus.PAID)
            throw new BusinessRuleException("Solo se pueden reembolsar pagos aprobados.");

        payment.Status = PaymentStatus.REFUNDED;
        payment.RefundedAt = PlatformTime.UtcNow();
        await _db.SaveChangesAsync(ct);

        string? tenantName = await _db.Tenants.AsNoTracking()
            .Where(t => t.Id == payment.TenantId)
            .Select(t => t.Name)
            .FirstOrDefaultAsync(ct);

        await _audit.LogAsync("subscription.refund", "payment", payment.Id.ToString(), payment.TenantId,
            $"Pago {payment.InvoiceNumber ?? payment.Reference} reembolsado ({payment.Currency} {payment.Amount:0.00})",
            new { payment.Amount, payment.Kind, payment.InvoiceNumber }, ct);

        return MapPayment(payment, tenantName);
    }

    public async Task<PagedResponse<PaymentDto>> ListAllPaymentsAsync(string? search, string? status, Guid? tenantId,
        int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<SubscriptionPayment> query = _db.SubscriptionPayments.AsNoTracking();
        if (tenantId is not null)
            query = query.Where(p => p.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse(status.Trim(), true, out PaymentStatus parsed))
            query = query.Where(p => p.Status == parsed);
        if (!string.IsNullOrWhiteSpace(search))
        {
            string like = $"%{search.Trim()}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.Reference, like)
                || (p.InvoiceNumber != null && EF.Functions.ILike(p.InvoiceNumber, like))
                || _db.Tenants.Any(t => t.Id == p.TenantId && (EF.Functions.ILike(t.Name, like) || EF.Functions.ILike(t.Slug, like))));
        }

        int total = await query.CountAsync(ct);
        List<SubscriptionPayment> rows = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        List<Guid> tenantIds = rows.Select(p => p.TenantId).Distinct().ToList();
        Dictionary<Guid, string> tenantNames = await _db.Tenants.AsNoTracking()
            .Where(t => tenantIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name, ct);

        List<PaymentDto> items = rows.Select(p => MapPayment(p, tenantNames.GetValueOrDefault(p.TenantId))).ToList();
        return new PagedResponse<PaymentDto>(items, total, page, pageSize);
    }

    // ---- Núcleo compartido ----

    private async Task ActivateSubscriptionAsync(
        Tenant tenant,
        Plan plan,
        BillingCycle cycle,
        QuoteDto quote,
        List<AddonSelectionDto> selection,
        SubscriptionPayment payment,
        string source,
        CancellationToken ct)
    {
        DateTime now = PlatformTime.UtcNow();
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        Subscription? active = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.TenantId == tenant.Id && s.Status == SubscriptionStatus.ACTIVE, ct);

        // Renovar los mismos términos antes de vencer extiende desde CurrentPeriodEnd; cualquier cambio aplica desde hoy.
        bool sameTerms = active is not null
            && active.PlanCode == plan.Code
            && active.Cycle == cycle
            && active.CurrentPeriodEnd > now
            && SameItems(active.Items, quote);

        DateTime start = sameTerms ? active!.CurrentPeriodEnd : now;
        DateTime end = cycle == BillingCycle.Yearly ? start.AddYears(1) : start.AddMonths(1);

        if (active is not null)
        {
            active.Status = SubscriptionStatus.ENDED;
            active.EndedAt = now;
            active.EndReason = sameTerms ? "renewed" : "plan_changed";
            await _db.SaveChangesAsync(ct);
        }

        string effectiveSource = source == "admin_manual"
            ? "admin_manual"
            : active is null && tenant.Status is TenantStatus.TRIAL or TenantStatus.EXPIRED
                ? "trial_conversion"
                : source;

        var sub = new Subscription
        {
            TenantId = tenant.Id,
            PlanCode = plan.Code,
            Cycle = cycle,
            Status = SubscriptionStatus.ACTIVE,
            Price = quote.PeriodTotal,
            Currency = plan.Currency,
            Items = ToItems(quote),
            StartedAt = now,
            CurrentPeriodEnd = end,
            Source = effectiveSource,
            CreatedAt = now,
        };
        _db.Subscriptions.Add(sub);
        await _db.SaveChangesAsync(ct);

        payment.SubscriptionId = sub.Id;
        await MarkPaidAsync(payment, ct);
        _db.SubscriptionPayments.Add(payment);

        await ReplaceAddonsAsync(_db, tenant.Id, selection, source, now, ct);

        tenant.PlanCode = plan.Code;
        tenant.Status = TenantStatus.ACTIVE;
        tenant.RenewsAt = end;
        tenant.SuspensionReason = null;
        tenant.SuspendedAt = null;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        _registry.Invalidate(tenant.Slug);
        _entitlements.Invalidate(tenant.Id);
    }

    public static async Task ReplaceAddonsAsync(
        PlatformDbContext db,
        Guid tenantId,
        IReadOnlyCollection<AddonSelectionDto> selection,
        string source,
        DateTime now,
        CancellationToken ct = default)
    {
        List<TenantAddon> owned = await db.TenantAddons.Where(a => a.TenantId == tenantId).ToListAsync(ct);
        foreach (TenantAddon removed in owned.Where(o => selection.All(s => s.Code != o.AddonCode)))
            db.TenantAddons.Remove(removed);

        foreach (AddonSelectionDto item in selection)
        {
            TenantAddon? existing = owned.FirstOrDefault(o => o.AddonCode == item.Code);
            if (existing is null)
            {
                db.TenantAddons.Add(new TenantAddon
                {
                    TenantId = tenantId,
                    AddonCode = item.Code,
                    Quantity = item.Quantity,
                    Source = source,
                    StartedAt = now,
                    UpdatedAt = now,
                });
            }
            else
            {
                existing.Quantity = item.Quantity;
                existing.PendingQuantity = null;
                existing.UpdatedAt = now;
            }
        }
    }

    public static List<SubscriptionItem> ToItems(QuoteDto quote) =>
        quote.Lines.Select(l => new SubscriptionItem
        {
            Code = l.Code,
            Name = l.Name,
            Quantity = l.Quantity,
            Monthly = l.Monthly,
        }).ToList();

    private static bool SameItems(List<SubscriptionItem> items, QuoteDto quote) =>
        items.Count == quote.Lines.Count
        && quote.Lines.All(l => items.Any(i => i.Code == l.Code && i.Quantity == l.Quantity));

    private static string AddonsSuffix(QuoteDto quote)
    {
        int count = quote.Lines.Count(l => l.Category != "base");
        return count == 0 ? "" : count == 1 ? " + 1 módulo" : $" + {count} módulos";
    }

    private async Task<(QuoteDto, List<AddonSelectionDto>)> QuoteForTenantAsync(
        Guid tenantId, Plan plan, IEnumerable<AddonSelectionDto>? selection, BillingCycle cycle, CancellationToken ct)
    {
        List<Addon> catalog = await _db.Addons.AsNoTracking().ToListAsync(ct);
        HashSet<string> keep = (await _db.TenantAddons.AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .Select(a => a.AddonCode)
            .ToListAsync(ct)).ToHashSet();
        return PricingCalculator.Quote(plan, catalog, selection, cycle, keep);
    }

    private async Task MarkPaidAsync(SubscriptionPayment payment, CancellationToken ct)
    {
        payment.Status = PaymentStatus.PAID;
        payment.PaidAt = PlatformTime.UtcNow();
        long seq = await _db.Database
            .SqlQueryRaw<long>($"SELECT nextval('{PlatformDbContext.Schema}.{PlatformDbContext.InvoiceSequence}') AS \"Value\"")
            .SingleAsync(ct);
        payment.InvoiceNumber = $"GAE-VET-{payment.PaidAt:yyyy}-{seq:D6}";
    }

    private async Task<PaymentDto> RecordDeclineAndThrowAsync(SubscriptionPayment payment, string reason, CancellationToken ct)
    {
        payment.Status = PaymentStatus.FAILED;
        payment.FailureReason = reason;
        _db.SubscriptionPayments.Add(payment);
        await _db.SaveChangesAsync(ct);

        string message = reason == "insufficient_funds"
            ? "La tarjeta no tiene fondos suficientes. Verifica tu medio de pago e intenta de nuevo."
            : "El pago no pudo procesarse. Verifica tus datos de tarjeta e intenta de nuevo.";
        throw new BusinessRuleException(message);
    }

    private static SubscriptionPayment NewPayment(
        Tenant tenant, Plan plan, BillingCycle cycle, string kind, decimal amount,
        string method, string? actor, string description) => new()
    {
        TenantId = tenant.Id,
        PlanCode = plan.Code,
        Cycle = cycle,
        Kind = kind,
        Amount = amount,
        Currency = plan.Currency,
        Status = PaymentStatus.PENDING,
        Method = method,
        CreatedBy = actor,
        Description = description,
        Reference = (method == "manual" ? "MAN-" : "SIM-") + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant(),
        CreatedAt = PlatformTime.UtcNow(),
    };

    private async Task<Tenant> LoadForPaymentAsync(Guid tenantId, CancellationToken ct)
    {
        Tenant tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct)
            ?? throw new NotFoundException("Empresa no encontrada");
        if (tenant.Status == TenantStatus.PROVISIONING)
            throw new BusinessRuleException("La empresa todavía se está creando.");
        if (tenant.Status == TenantStatus.SUSPENDED)
            throw new CodedException(StatusCodes.Status403Forbidden, ErrorCodes.CompanySuspended,
                "La empresa está suspendida. Contacta al proveedor del servicio");
        return tenant;
    }

    private void EnsureSimulationEnabled()
    {
        if (!_config.GetValue("Billing:SimulatedPayments", true))
            throw new StatusException(StatusCodes.Status501NotImplemented, "La pasarela de pagos aún no está configurada.");
    }

    private static BillingCycle ParseCycle(string? raw) =>
        Enum.TryParse(raw?.Trim(), true, out BillingCycle parsed)
            ? parsed
            : throw new BadRequestException("Ciclo de facturación inválido (Monthly | Yearly).");

    /// <summary>Valida el número de tarjeta (Luhn) y simula la respuesta. Solo devuelve últimos 4 dígitos.</summary>
    internal static (string Last4, string? Decline) ValidateAndChargeCard(string? raw)
    {
        string pan = new((raw ?? "").Where(char.IsDigit).ToArray());
        if (pan.Length is < 13 or > 19 || !Luhn(pan))
            throw new BadRequestException("El número de tarjeta no es válido.");

        string last4 = pan[^4..];
        return pan switch
        {
            "4000000000000002" => (last4, "card_declined"),
            "4000000000009995" => (last4, "insufficient_funds"),
            _ => (last4, null),
        };
    }

    internal static bool Luhn(string pan)
    {
        int sum = 0;
        bool dbl = false;
        for (int i = pan.Length - 1; i >= 0; i--)
        {
            int d = pan[i] - '0';
            if (dbl && (d *= 2) > 9) d -= 9;
            sum += d;
            dbl = !dbl;
        }
        return sum % 10 == 0;
    }

    private static PaymentDto MapPayment(SubscriptionPayment p, string? tenantName) => new(
        p.Id,
        p.TenantId,
        tenantName,
        p.Kind,
        p.PlanCode,
        p.Cycle?.ToString(),
        p.Amount,
        p.Currency,
        p.Status.ToString(),
        p.Method,
        p.CardLast4,
        p.Reference,
        p.InvoiceNumber,
        p.Description,
        p.FailureReason,
        p.CreatedAt,
        p.PaidAt,
        p.RefundedAt);
}

public sealed class AdminSubscriptionService : IAdminSubscriptionService
{
    private readonly PlatformDbContext _db;
    private readonly IPlanLimitService _limits;
    private readonly ITenantRegistry _registry;
    private readonly IEntitlementService _entitlements;
    private readonly IPlatformAuditService _audit;

    public AdminSubscriptionService(
        PlatformDbContext db,
        IPlanLimitService limits,
        ITenantRegistry registry,
        IEntitlementService entitlements,
        IPlatformAuditService audit)
    {
        _db = db;
        _limits = limits;
        _registry = registry;
        _entitlements = entitlements;
        _audit = audit;
    }

    public async Task<List<SubscriptionDto>> HistoryAsync(Guid tenantId, CancellationToken ct = default)
    {
        if (!await _db.Tenants.AsNoTracking().AnyAsync(t => t.Id == tenantId, ct))
            throw new NotFoundException("Empresa no encontrada");

        return (await _db.Subscriptions.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .OrderByDescending(s => s.StartedAt)
            .ToListAsync(ct))
            .Select(SubscriptionMapper.ToDto)
            .ToList();
    }

    public async Task<TenantSubscriptionResponse> SetAddonsAsync(Guid tenantId, SetTenantAddonsRequest request,
        CancellationToken ct = default)
    {
        Tenant tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct)
            ?? throw new NotFoundException("Empresa no encontrada");

        Plan plan = await AddonService.FindPlanAsync(_db, tenant.PlanCode, allowInactive: true, ct: ct);
        List<Addon> catalog = await _db.Addons.AsNoTracking().ToListAsync(ct);
        List<AddonSelectionDto> before = await _db.TenantAddons.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.Quantity > 0)
            .Select(a => new AddonSelectionDto(a.AddonCode, a.Quantity))
            .ToListAsync(ct);

        HashSet<string> keep = before.Select(b => b.Code).ToHashSet();
        Subscription? active = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Status == SubscriptionStatus.ACTIVE, ct);

        (QuoteDto quote, List<AddonSelectionDto> selection) = PricingCalculator.Quote(
            plan, catalog, request.Addons, active?.Cycle ?? BillingCycle.Monthly, keep);
        await _limits.AssertUsageFitsAsync(tenantId, plan, selection, ct);

        DateTime now = PlatformTime.UtcNow();
        await SubscriptionBillingService.ReplaceAddonsAsync(_db, tenantId, selection, "admin", now, ct);

        if (active is not null)
        {
            active.Price = quote.PeriodTotal;
            active.Items = SubscriptionBillingService.ToItems(quote);
        }

        await _db.SaveChangesAsync(ct);
        _registry.Invalidate(tenant.Slug);
        _entitlements.Invalidate(tenantId);

        await _audit.LogAsync("tenant.set_addons", "tenant", tenantId.ToString(), tenantId,
            $"Módulos de «{tenant.Name}» ajustados manualmente por plataforma",
            new { before, after = selection, reason = request.Reason?.Trim() }, ct);

        return await _limits.GetTenantSubscriptionAsync(tenantId, ct);
    }
}
