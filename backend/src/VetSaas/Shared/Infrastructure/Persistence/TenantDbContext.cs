using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Shared.Infrastructure.Persistence;

/// <summary>
/// Datos de negocio de UNA empresa. El modelo no nombra ningún schema ni lleva columna de empresa:
/// cada conexión se abre apuntando al schema de la empresa de la petición (<see cref="TenantSchemaConnectionInterceptor"/>).
/// Los DbSet de cada módulo se declaran en su propio archivo parcial (Modules/*/Infrastructure/*DbSets.cs).
/// </summary>
public partial class TenantDbContext : DbContext
{
    private readonly ITenantContext _tenant;

    public TenantDbContext(DbContextOptions<TenantDbContext> options, ITenantContext tenant) : base(options)
    {
        _tenant = tenant;
    }

    /// <summary>Schema de la empresa actual; lanza si la petición no tiene empresa resuelta.</summary>
    public string TenantSchemaName => _tenant.Schema;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TenantDbContext).Assembly,
            type => type.Namespace is not null && type.Namespace.StartsWith("VetSaas.Modules.", StringComparison.Ordinal)
                    && !type.Namespace.StartsWith("VetSaas.Modules.Platform", StringComparison.Ordinal));

        // Como en el backend anterior, borrar un registro referenciado falla en la base en vez de arrastrar a otros.
        // Las composiciones (padre dueño de sus hijos) se declaran como Cascade en la configuración de cada módulo
        // y esas se respetan; las tablas puente de los muchos-a-muchos también conservan su cascada.
        foreach (IMutableForeignKey foreignKey in modelBuilder.Model.GetEntityTypes()
                     .Where(entityType => !entityType.IsPropertyBag)
                     .SelectMany(entityType => entityType.GetForeignKeys()))
        {
            if (((IConventionForeignKey)foreignKey).GetDeleteBehaviorConfigurationSource() != ConfigurationSource.Explicit)
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }

        UuidV7Keys.Apply(modelBuilder);
    }

    /// <summary>
    /// Ejecuta la operación dentro de una transacción (equivale a @Transactional): si ya hay una abierta la reutiliza,
    /// así un servicio puede llamar a otro sin anidar transacciones.
    /// </summary>
    public async Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct = default)
    {
        if (Database.CurrentTransaction is not null) return await work();
        await using var transaction = await Database.BeginTransactionAsync(ct);
        T result = await work();
        await transaction.CommitAsync(ct);
        return result;
    }

    public Task InTransactionAsync(Func<Task> work, CancellationToken ct = default) =>
        InTransactionAsync(async () => { await work(); return true; }, ct);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Todo instante en UTC (ADR 0003 §5); el día y la hora de la sucursal se calculan con IBranchClock.
        // Las fechas de calendario (nacimiento, vencimiento de un lote, ruta del día) son DateOnly → date.
        configurationBuilder.Properties<DateTime>().HaveColumnType("timestamp with time zone");
        configurationBuilder.Properties<decimal>().HavePrecision(19, 2);
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(60);
    }
}
