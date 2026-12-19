using System.Globalization;
using HotChocolate;
using HotChocolate.AspNetCore;
using HotChocolate.Execution;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Time;

namespace VetSaas.Modules.Reports;

public interface IReportsService
{
    Task<ReportsDashboard> DashboardAsync(ReportFiltersInput? input, CancellationToken ct);
    Task<ReportCollection> CollectionAsync(ReportModule module, ReportFiltersInput? input, CancellationToken ct);
}

/// <summary>Arma el tablero con los proveedores de cada módulo, en el orden del enum (como ReportsAggregationService).</summary>
public sealed class ReportsService : IReportsService
{
    private readonly IReadOnlyList<IReportDataProvider> _providers;
    private readonly IBranchClock _clock;

    public ReportsService(IEnumerable<IReportDataProvider> providers, IBranchClock clock)
    {
        _providers = providers.OrderBy(p => p.Module).ToList();
        _clock = clock;
    }

    public async Task<ReportsDashboard> DashboardAsync(ReportFiltersInput? input, CancellationToken ct)
    {
        ReportFilters filters = ReportFilters.FromInput(input, _clock.UtcNow, _clock.ZoneOf(_clock.CurrentBranchId));
        var collections = new List<ReportCollection>();
        // Secuencial: todos los proveedores comparten la conexión del DbContext del tenant.
        foreach (IReportDataProvider provider in _providers.Where(p => filters.Includes(p.Module)))
            collections.Add(await provider.BuildAsync(filters, ct));

        return new ReportsDashboard { GeneratedAt = GeneratedAt(), Filters = filters.ToState(), Collections = collections };
    }

    public Task<ReportCollection> CollectionAsync(ReportModule module, ReportFiltersInput? input, CancellationToken ct)
    {
        IReportDataProvider provider = _providers.FirstOrDefault(p => p.Module == module)
            ?? throw new InvalidArgumentException("No existe un proveedor para " + module);
        return provider.BuildAsync(ReportFilters.FromInput(input, _clock.UtcNow, _clock.ZoneOf(_clock.CurrentBranchId)), ct);
    }

    /// <summary>Como OffsetDateTime.now().toString() de Java: hora local con su desfase.</summary>
    private string GeneratedAt()
    {
        DateTime utc = _clock.UtcNow;
        DateTime local = _clock.ToLocal(utc, _clock.CurrentBranchId);
        TimeSpan offset = local - DateTime.SpecifyKind(utc, DateTimeKind.Unspecified);
        offset = TimeSpan.FromMinutes(Math.Round(offset.TotalMinutes / 15) * 15);
        return new DateTimeOffset(local, offset).ToString("yyyy-MM-dd'T'HH:mm:ss.ffffffzzz", CultureInfo.InvariantCulture);
    }
}

/// <summary>Raíz GraphQL: reportsDashboard(filters) y reportCollection(module, filters).</summary>
public sealed class ReportsQuery
{
    public Task<ReportsDashboard> GetReportsDashboard(ReportFiltersInput? filters, [Service] IReportsService reports, CancellationToken ct) =>
        reports.DashboardAsync(filters, ct);

    public Task<ReportCollection> GetReportCollection(ReportModule module, ReportFiltersInput? filters, [Service] IReportsService reports,
        CancellationToken ct) => reports.CollectionAsync(module, filters, ct);
}

/// <summary>Expone el mensaje de las excepciones de negocio; el resto queda como error genérico (y se registra en el log).</summary>
public sealed class ReportsErrorFilter(ILogger logger) : IErrorFilter
{
    public IError OnError(IError error)
    {
        if (error.Exception is ApiException api) return error.WithMessage(api.Message).WithException(null);
        if (error.Exception is not null) logger.LogError(error.Exception, "Error inesperado en GraphQL de reportes ({Path})", error.Path);
        return error;
    }
}

public static class ReportsModule
{
    public const string Path = "/api/reports/graphql";

    public static IServiceCollection AddReports(this IServiceCollection services)
    {
        services.AddScoped<ReportDb>();
        services.AddScoped<IReportDataProvider, SalesReportProvider>();
        services.AddScoped<IReportDataProvider, InventoryReportProvider>();
        services.AddScoped<IReportDataProvider, FinanceReportProvider>();
        services.AddScoped<IReportDataProvider, ClinicReportProvider>();
        services.AddScoped<IReportDataProvider, FieldworkReportProvider>();
        services.AddScoped<IReportDataProvider, CashboxReportProvider>();
        services.AddScoped<IReportDataProvider, CustomersReportProvider>();
        services.AddScoped<IReportDataProvider, AnimalsReportProvider>();
        services.AddScoped<IReportDataProvider, EmployeesReportProvider>();
        services.AddScoped<IReportDataProvider, BranchesReportProvider>();
        services.AddScoped<IReportDataProvider, UsersReportProvider>();
        services.AddScoped<IReportDataProvider, PublicPortalReportProvider>();
        services.AddScoped<IReportsService, ReportsService>();

        services.AddGraphQLServer()
            .AddQueryType<ReportsQuery>()
            // HotChocolate 16 aísla los servicios del esquema: lo que viene de la app se comparte explícitamente.
            .AddApplicationService<ILoggerFactory>()
            .AddErrorFilter(sp => new ReportsErrorFilter(sp.GetRequiredService<ILoggerFactory>().CreateLogger<ReportsErrorFilter>()))
            .ModifyOptions(o =>
            {
                // Los resolvers comparten el DbContext del tenant: nunca en paralelo.
                o.DefaultResolverStrategy = HotChocolate.Execution.ExecutionStrategy.Serial;
                // Desde HotChocolate 14 cada resolver abre su propio scope de DI por defecto; aquí deben usar el de la
                // petición HTTP, que es donde el middleware de tenancy dejó resuelta la empresa (ITenantContext).
                o.DefaultQueryDependencyInjectionScope = HotChocolate.Types.DependencyInjectionScope.Request;
            });
        return services;
    }

    /// <summary>Solo POST (como Spring GraphQL); sin IDE embebido. Roles ADMIN/MANAGER vía AccessRules (/api/reports/**).</summary>
    public static void MapReportsEndpoints(this WebApplication app) =>
        app.MapGraphQL(Path).WithOptions(options =>
        {
            options.EnableGetRequests = false;
            options.EnableSchemaRequests = app.Environment.IsDevelopment();
            options.Tool.Enable = false;
        });
}
