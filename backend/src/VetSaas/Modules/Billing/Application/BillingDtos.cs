namespace VetSaas.Modules.Billing.Application;

public sealed record PlanDto(
    string Code,
    string Name,
    decimal MonthlyPrice,
    string Currency,
    int MaxUsers,
    int MaxBranches,
    int YearlyMonths,
    int BundleMinAddons,
    decimal BundleDiscountPercent,
    string[] Features,
    string SupportLevel,
    bool Highlighted,
    bool IsActive);

public sealed record AdminPlanDto(
    Guid Id,
    string Code,
    string Name,
    decimal MonthlyPrice,
    string Currency,
    int MaxUsers,
    int MaxBranches,
    int YearlyMonths,
    int BundleMinAddons,
    decimal BundleDiscountPercent,
    string[] Features,
    string SupportLevel,
    bool Highlighted,
    bool IsActive,
    int SortOrder,
    int TenantsCount);

public sealed record SavePlanDto(
    string Code,
    string Name,
    decimal MonthlyPrice,
    string Currency,
    int MaxUsers,
    int MaxBranches,
    int YearlyMonths,
    int BundleMinAddons,
    decimal BundleDiscountPercent,
    string[]? Features,
    string SupportLevel,
    bool Highlighted,
    bool IsActive,
    int SortOrder);

public sealed record AddonTierDto(int? UpTo, decimal Price);

public sealed record AddonDto(
    string Code,
    string Name,
    string Description,
    string Category,
    string PricingModel,
    decimal UnitPrice,
    int UnitSize,
    string UnitLabel,
    List<AddonTierDto> Tiers,
    string? Resource,
    string? QuotaMetric,
    int? MaxQuantity,
    bool CountsForBundle,
    int SortOrder);

public sealed record AdminAddonDto(
    Guid Id,
    string Code,
    string Name,
    string Description,
    string Category,
    string PricingModel,
    decimal UnitPrice,
    int UnitSize,
    string UnitLabel,
    List<AddonTierDto> Tiers,
    string? Resource,
    string? QuotaMetric,
    int? MaxQuantity,
    bool CountsForBundle,
    bool IsActive,
    int SortOrder,
    int TenantsCount);

public sealed record SaveAddonDto(
    string Code,
    string Name,
    string Description,
    string Category,
    string PricingModel,
    decimal UnitPrice,
    int UnitSize,
    string UnitLabel,
    List<AddonTierDto>? Tiers,
    string? Resource,
    string? QuotaMetric,
    int? MaxQuantity,
    bool CountsForBundle,
    bool IsActive,
    int SortOrder);

public sealed record PlansCatalogResponse(
    PlanDto? Plan,
    List<PlanDto> Plans,
    List<AddonDto> Addons);

public sealed record QuoteRequestDto(
    string? PlanCode,
    string? Cycle,
    List<AddonSelectionDto>? Addons);

public sealed record SubscriptionItemDto(string Code, string Name, int Quantity, decimal Monthly);

public sealed record SubscriptionDto(
    Guid Id,
    string PlanCode,
    string Cycle,
    string Status,
    decimal Price,
    string Currency,
    DateTime StartedAt,
    DateTime CurrentPeriodEnd,
    DateTime? EndedAt,
    string Source,
    string? EndReason,
    bool CancelAtPeriodEnd,
    List<SubscriptionItemDto> Items);

public sealed record UsageItemDto(int Used, int Limit);

public sealed record QuotaUsageDto(string Metric, int Used, int Limit);

/// <summary>Módulo contratado por una clínica. PendingQuantity = cantidad que regirá desde el próximo período (0 = baja).</summary>
public sealed record TenantAddonDto(
    string Code,
    string Name,
    string Category,
    int Quantity,
    int? PendingQuantity,
    string UnitLabel);

/// <summary>Estado comercial completo de la clínica: módulos, límites, uso, suscripción y cotización de renovación.</summary>
public sealed record TenantSubscriptionResponse(
    string Status,
    string PlanCode,
    string PlanName,
    DateTime? TrialEndsAt,
    DateTime? RenewsAt,
    bool IsTrial,
    string[] Features,
    List<TenantAddonDto> Addons,
    UsageItemDto Users,
    UsageItemDto Branches,
    List<QuotaUsageDto> Quotas,
    SubscriptionDto? Subscription,
    QuoteDto? RenewalQuote);

public sealed record CheckoutRequest(
    string? PlanCode,
    string Cycle,
    string CardNumber,
    List<AddonSelectionDto>? Addons);

public sealed record ChangeAddonsRequest(
    List<AddonSelectionDto> Addons,
    string? CardNumber = null);

public sealed record ChangeAddonsResponse(
    PaymentDto? Payment,
    decimal ChargedNow,
    List<TenantAddonDto> Addons,
    string Message);

public sealed record SetTenantAddonsRequest(
    List<AddonSelectionDto> Addons,
    string? Reason = null);

public sealed record ManualActivationRequest(
    string? PlanCode,
    string Cycle,
    decimal? Amount = null,
    string? Reference = null,
    string? Note = null,
    List<AddonSelectionDto>? Addons = null);

public sealed record PaymentDto(
    Guid Id,
    Guid TenantId,
    string? TenantName,
    string Kind,
    string PlanCode,
    string? Cycle,
    decimal Amount,
    string Currency,
    string Status,
    string Method,
    string? CardLast4,
    string Reference,
    string? InvoiceNumber,
    string Description,
    string? FailureReason,
    DateTime CreatedAt,
    DateTime? PaidAt,
    DateTime? RefundedAt);

public sealed record BillingJobResultDto(
    int TrialsExpired,
    int SubscriptionsCancelled,
    int SubscriptionsLapsed,
    int AddonsApplied);
