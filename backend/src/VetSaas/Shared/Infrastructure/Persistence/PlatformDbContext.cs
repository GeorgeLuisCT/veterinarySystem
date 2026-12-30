using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using VetSaas.Modules.Billing.Domain;
using VetSaas.Modules.Notifications;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Shared.Infrastructure.Json;

namespace VetSaas.Shared.Infrastructure.Persistence;

/// <summary>
/// Datos globales de la plataforma (empresas, superadmins, planes, módulos y suscripciones), en el schema «platform».
/// Aquí no hay datos de negocio: esos viven en el schema de cada empresa (<see cref="TenantDbContext"/>).
/// </summary>
public class PlatformDbContext : DbContext
{
    public const string Schema = "platform";
    public const string InvoiceSequence = "invoice_number_seq";

    public PlatformDbContext(DbContextOptions<PlatformDbContext> options) : base(options) { }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<PlatformAdmin> Admins => Set<PlatformAdmin>();
    public DbSet<PlatformAuditLog> AuditLogs => Set<PlatformAuditLog>();
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<Addon> Addons => Set<Addon>();
    public DbSet<TenantAddon> TenantAddons => Set<TenantAddon>();
    public DbSet<UsageCounter> UsageCounters => Set<UsageCounter>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<SubscriptionPayment> SubscriptionPayments => Set<SubscriptionPayment>();
    public DbSet<PlatformRefreshToken> RefreshTokens => Set<PlatformRefreshToken>();
    public DbSet<PlatformPasswordResetToken> PasswordResetTokens => Set<PlatformPasswordResetToken>();
    public DbSet<EmailMessage> EmailOutbox => Set<EmailMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasSequence<long>(InvoiceSequence, Schema).StartsAt(1).IncrementsBy(1);

        modelBuilder.Entity<Tenant>(e =>
        {
            e.HasIndex(t => t.Slug).IsUnique();
            e.HasIndex(t => t.SchemaName).IsUnique();
            e.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(t => t.PlanCode).HasMaxLength(50).HasDefaultValue("clinica");
        });

        modelBuilder.Entity<PlatformAdmin>(e =>
        {
            e.HasIndex(a => a.Email).IsUnique();
            // Los superadmins que ya existían quedan como dueños.
            e.Property(a => a.Role).HasConversion<string>().HasMaxLength(20).HasDefaultValue(PlatformRole.OWNER).HasSentinel((PlatformRole)(-1));
        });

        // Sesiones y recuperación de superadmins, y bandeja de salida de correo: marcas en UTC (timestamptz).
        modelBuilder.Entity<PlatformRefreshToken>(e =>
        {
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasIndex(t => t.FamilyId);
            e.HasIndex(t => t.AdminId);
            e.HasOne<PlatformAdmin>().WithMany().HasForeignKey(t => t.AdminId).OnDelete(DeleteBehavior.Cascade);
            Utc(e.Property(t => t.CreatedAt), e.Property(t => t.ExpiresAt), e.Property(t => t.RevokedAt));
        });

        modelBuilder.Entity<PlatformPasswordResetToken>(e =>
        {
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasIndex(t => t.AdminId);
            e.HasOne<PlatformAdmin>().WithMany().HasForeignKey(t => t.AdminId).OnDelete(DeleteBehavior.Cascade);
            Utc(e.Property(t => t.CreatedAt), e.Property(t => t.ExpiresAt), e.Property(t => t.UsedAt),
                e.Property(t => t.InvalidatedAt));
        });

        modelBuilder.Entity<EmailMessage>(e =>
        {
            e.Property(m => m.Kind).HasMaxLength(60);
            e.Property(m => m.TenantSlug).HasMaxLength(40);
            e.Property(m => m.ToEmail).HasMaxLength(160);
            e.Property(m => m.ToName).HasMaxLength(160);
            e.Property(m => m.Subject).HasMaxLength(300);
            e.Property(m => m.LastError).HasMaxLength(1000);
            e.Property(m => m.ProviderMessageId).HasMaxLength(200);
            e.Property(m => m.Status).HasConversion<string>().HasMaxLength(10);
            e.HasIndex(m => new { m.Status, m.NextAttemptAt });
            Utc(e.Property(m => m.NextAttemptAt), e.Property(m => m.LockedUntil), e.Property(m => m.CreatedAt),
                e.Property(m => m.SentAt));
        });

        modelBuilder.Entity<PlatformAuditLog>(e =>
        {
            e.HasIndex(a => a.CreatedAt);
            e.HasIndex(a => new { a.TenantId, a.CreatedAt });
            e.Property(a => a.Metadata).HasColumnType("jsonb");
        });

        modelBuilder.Entity<Plan>(e =>
        {
            e.HasIndex(p => p.Code).IsUnique();
            e.Property(p => p.MonthlyPrice).HasPrecision(12, 2);
            e.Property(p => p.BundleDiscountPercent).HasPrecision(5, 2);
            e.Property(p => p.Features)
                .HasColumnType("jsonb")
                .HasConversion(JsonConverter<string[]>(() => []), JsonComparer<string[]>());
        });

        modelBuilder.Entity<Addon>(e =>
        {
            e.HasIndex(a => a.Code).IsUnique();
            e.Property(a => a.PricingModel).HasConversion<string>().HasMaxLength(20);
            e.Property(a => a.UnitPrice).HasPrecision(12, 2);
            e.Property(a => a.Tiers)
                .HasColumnType("jsonb")
                .HasConversion(JsonConverter<List<AddonTier>>(() => []), JsonComparer<List<AddonTier>>());
        });

        modelBuilder.Entity<TenantAddon>(e =>
        {
            e.HasIndex(a => new { a.TenantId, a.AddonCode }).IsUnique();
            e.HasOne<Tenant>().WithMany().HasForeignKey(a => a.TenantId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UsageCounter>(e =>
        {
            e.HasKey(u => new { u.TenantId, u.Metric, u.Period });
            e.HasOne<Tenant>().WithMany().HasForeignKey(u => u.TenantId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Subscription>(e =>
        {
            e.Property(s => s.Cycle).HasConversion<string>().HasMaxLength(10);
            e.Property(s => s.Status).HasConversion<string>().HasMaxLength(10);
            e.Property(s => s.Price).HasPrecision(12, 2);
            e.Property(s => s.Items)
                .HasColumnType("jsonb")
                .HasConversion(JsonConverter<List<SubscriptionItem>>(() => []), JsonComparer<List<SubscriptionItem>>());
            e.HasOne<Tenant>().WithMany().HasForeignKey(s => s.TenantId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(s => new { s.TenantId, s.StartedAt });
            // A lo sumo una suscripción ACTIVE por empresa.
            e.HasIndex(s => s.TenantId)
                .IsUnique()
                .HasFilter("status = 'ACTIVE'")
                .HasDatabaseName("ux_subscriptions_active_tenant");
        });

        modelBuilder.Entity<SubscriptionPayment>(e =>
        {
            e.Property(p => p.Cycle).HasConversion<string>().HasMaxLength(10);
            e.Property(p => p.Status).HasConversion<string>().HasMaxLength(15);
            e.Property(p => p.Amount).HasPrecision(12, 2);
            e.HasOne<Tenant>().WithMany().HasForeignKey(p => p.TenantId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(p => new { p.TenantId, p.CreatedAt });
            e.HasIndex(p => new { p.Status, p.CreatedAt });
            e.HasIndex(p => p.InvoiceNumber).IsUnique().HasFilter("invoice_number IS NOT NULL");
        });

        UuidV7Keys.Apply(modelBuilder);
    }

    private static void Utc(params Microsoft.EntityFrameworkCore.Metadata.Builders.PropertyBuilder[] properties)
    {
        foreach (var property in properties) property.HasColumnType("timestamp with time zone");
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Todo instante en UTC (ADR 0003 §5).
        configurationBuilder.Properties<DateTime>().HaveColumnType("timestamp with time zone");
    }

    private static ValueConverter<T, string> JsonConverter<T>(Func<T> fallback) =>
        new(
            v => JsonSerializer.Serialize(v, JsonSetup.Options),
            v => string.IsNullOrWhiteSpace(v) ? fallback() : JsonSerializer.Deserialize<T>(v, JsonSetup.Options) ?? fallback());

    private static ValueComparer<T> JsonComparer<T>() =>
        new(
            (a, b) => JsonSerializer.Serialize(a, JsonSetup.Options) == JsonSerializer.Serialize(b, JsonSetup.Options),
            v => JsonSerializer.Serialize(v, JsonSetup.Options).GetHashCode(),
            v => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(v, JsonSetup.Options), JsonSetup.Options)!);
}
