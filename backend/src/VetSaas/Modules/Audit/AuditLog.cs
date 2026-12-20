using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Json;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Time;

namespace VetSaas.Modules.Audit;

/// <summary>
/// Registro de auditoría de la clínica (ADR 0003 §7). SOLO DE ANEXADO: un trigger de PostgreSQL rechaza UPDATE, DELETE y TRUNCATE.
/// Se escribe en la misma transacción que el cambio (<see cref="IAuditLog.Stage"/> + el SaveChanges del servicio).
/// La empresa es implícita (cada clínica tiene su schema).
/// </summary>
[Table("audit_logs")]
public class AuditLog
{
    public Guid Id { get; set; }
    /// <summary>Instante UTC (timestamptz).</summary>
    public DateTime OccurredAt { get; set; }
    public string Event { get; set; } = null!;
    public string Category { get; set; } = null!;
    public string EntityType { get; set; } = null!;
    public string? EntityId { get; set; }
    public string Summary { get; set; } = null!;
    public Guid? BranchId { get; set; }
    public Guid? ActorUserId { get; set; }
    public string? ActorEmail { get; set; }
    /// <summary>Correo del superadmin si la acción se hizo en una sesión de soporte (impersonación).</summary>
    public string? ImpersonatedBy { get; set; }
    public string? Ip { get; set; }
    /// <summary>Estado anterior (JSON).</summary>
    public string? Before { get; set; }
    /// <summary>Estado posterior (JSON).</summary>
    public string? After { get; set; }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.OccurredAt).HasColumnType("timestamp with time zone");
        builder.Property(a => a.Event).HasMaxLength(80);
        builder.Property(a => a.Category).HasMaxLength(30);
        builder.Property(a => a.EntityType).HasMaxLength(40);
        builder.Property(a => a.EntityId).HasMaxLength(80);
        builder.Property(a => a.Summary).HasMaxLength(500);
        builder.Property(a => a.ActorEmail).HasMaxLength(160);
        builder.Property(a => a.ImpersonatedBy).HasMaxLength(160);
        builder.Property(a => a.Ip).HasMaxLength(64);
        builder.Property(a => a.Before).HasColumnType("jsonb");
        builder.Property(a => a.After).HasColumnType("jsonb");
        builder.HasIndex(a => a.OccurredAt);
        builder.HasIndex(a => new { a.EntityType, a.EntityId });
        builder.HasIndex(a => a.ActorUserId);
        builder.HasIndex(a => a.Event);
    }
}

/// <summary>Autor explícito cuando aún no hay sesión (inicio de sesión, recuperación de contraseña).</summary>
public sealed record AuditActor(Guid? UserId, string? Email);

public interface IAuditLog
{
    /// <summary>
    /// Agrega el evento al DbContext de la clínica: se guarda con el próximo SaveChanges del servicio, en su misma transacción.
    /// Autor, IP, sucursal e impersonación salen de la sesión salvo que se indiquen.
    /// </summary>
    void Stage(string eventCode, string entityType, string? entityId, string summary, object? before = null, object? after = null,
        Guid? branchId = null, AuditActor? actor = null);

    /// <summary>Stage + SaveChanges (para eventos sin otro cambio que guardar, p. ej. un login fallido).</summary>
    Task WriteAsync(string eventCode, string entityType, string? entityId, string summary, object? before = null, object? after = null,
        Guid? branchId = null, AuditActor? actor = null, CancellationToken ct = default);
}

public sealed class AuditLogService : IAuditLog
{
    private static readonly JsonSerializerOptions Json = JsonSetup.Options;

    private readonly TenantDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IHttpContextAccessor _http;
    private readonly IBranchClock _clock;

    public AuditLogService(TenantDbContext db, ICurrentUser user, IHttpContextAccessor http, IBranchClock clock)
    {
        _db = db;
        _user = user;
        _http = http;
        _clock = clock;
    }

    public void Stage(string eventCode, string entityType, string? entityId, string summary, object? before = null,
        object? after = null, Guid? branchId = null, AuditActor? actor = null)
    {
        AuditEventInfo info = AuditEvents.Find(eventCode)
            ?? throw new InvalidOperationException($"Evento de auditoría «{eventCode}» no está en AuditEvents.");
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Ids.New(),
            OccurredAt = _clock.UtcNow,
            Event = info.Code,
            Category = info.Category,
            EntityType = entityType,
            EntityId = entityId,
            Summary = summary.Length > 500 ? summary[..500] : summary,
            BranchId = branchId ?? _user.BranchId,
            ActorUserId = actor?.UserId ?? _user.UserId,
            ActorEmail = actor?.Email ?? _user.Email,
            ImpersonatedBy = _user.ImpersonatedBy,
            Ip = _http.HttpContext?.Connection.RemoteIpAddress?.ToString(),
            Before = before is null ? null : JsonSerializer.Serialize(before, Json),
            After = after is null ? null : JsonSerializer.Serialize(after, Json),
        });
    }

    public async Task WriteAsync(string eventCode, string entityType, string? entityId, string summary, object? before = null,
        object? after = null, Guid? branchId = null, AuditActor? actor = null, CancellationToken ct = default)
    {
        Stage(eventCode, entityType, entityId, summary, before, after, branchId, actor);
        await _db.SaveChangesAsync(ct);
    }
}

// ---------------------------------------------------------------- consulta

public sealed record AuditLogResponse(
    Guid Id,
    DateTimeOffset OccurredAt,
    string Event,
    string EventLabel,
    string Category,
    string EntityType,
    string? EntityId,
    string Summary,
    Guid? BranchId,
    Guid? ActorUserId,
    string? ActorEmail,
    string? ImpersonatedBy,
    string? Ip,
    JsonElement? Before,
    JsonElement? After);

public sealed record AuditCatalogResponse(IReadOnlyList<AuditEventInfo> Events, IReadOnlyDictionary<string, string> Categories);

public sealed record AuditQuery(DateOnly? From, DateOnly? To, string? Event, string? Category, Guid? UserId, string? EntityType,
    string? EntityId, BranchFilter Branches, string? Q, int Page = 0, int Size = 20);

public interface IAuditQueryService
{
    Task<PaginatedResponse<AuditLogResponse>> QueryAsync(AuditQuery query, CancellationToken ct = default);
}

public sealed class AuditQueryService : IAuditQueryService
{
    private readonly TenantDbContext _db;
    private readonly IBranchClock _clock;

    public AuditQueryService(TenantDbContext db, IBranchClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<PaginatedResponse<AuditLogResponse>> QueryAsync(AuditQuery query, CancellationToken ct = default)
    {
        IQueryable<AuditLog> q = _db.AuditLogs.AsNoTracking();
        // Los días se cuentan en la zona de la sucursal de la sesión (ADR 0003 §5); la columna está en UTC.
        Guid? zoneBranch = query.Branches.Single ?? _clock.CurrentBranchId;
        if (query.From is { } from)
        {
            DateTime start = _clock.ToUtc(from.ToDateTime(TimeOnly.MinValue), zoneBranch);
            q = q.Where(a => a.OccurredAt >= start);
        }
        if (query.To is { } to)
        {
            DateTime end = _clock.ToUtc(to.AddDays(1).ToDateTime(TimeOnly.MinValue), zoneBranch);
            q = q.Where(a => a.OccurredAt < end);
        }
        if (!string.IsNullOrWhiteSpace(query.Event)) q = q.Where(a => a.Event == query.Event.Trim());
        if (!string.IsNullOrWhiteSpace(query.Category)) q = q.Where(a => a.Category == query.Category.Trim());
        if (query.UserId is { } userId) q = q.Where(a => a.ActorUserId == userId);
        if (!string.IsNullOrWhiteSpace(query.EntityType)) q = q.Where(a => a.EntityType == query.EntityType.Trim());
        if (!string.IsNullOrWhiteSpace(query.EntityId)) q = q.Where(a => a.EntityId == query.EntityId.Trim());
        q = q.InBranches(query.Branches, a => a.BranchId);
        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            string like = $"%{query.Q.Trim()}%";
            q = q.Where(a => EF.Functions.ILike(a.Summary, like) || EF.Functions.ILike(a.ActorEmail ?? "", like));
        }

        PaginatedResponse<AuditLog> page = await q.OrderByDescending(a => a.OccurredAt).ThenByDescending(a => a.Id)
            .ToPageAsync(query.Page, Math.Clamp(query.Size, 1, 200), ct);
        return page.Map(a => new AuditLogResponse(a.Id, new DateTimeOffset(DateTime.SpecifyKind(a.OccurredAt, DateTimeKind.Utc)),
            a.Event, AuditEvents.Find(a.Event)?.Label ?? a.Event, a.Category, a.EntityType, a.EntityId, a.Summary, a.BranchId,
            a.ActorUserId, a.ActorEmail, a.ImpersonatedBy, a.Ip, Parse(a.Before), Parse(a.After)));
    }

    private static JsonElement? Parse(string? json) => json is null ? null : JsonDocument.Parse(json).RootElement.Clone();
}

public static class AuditModule
{
    public static IServiceCollection AddAudit(this IServiceCollection services)
    {
        services.AddScoped<IAuditLog, AuditLogService>();
        services.AddScoped<IAuditQueryService, AuditQueryService>();
        return services;
    }

    public static void MapAuditEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/audit-logs").WithTags("Audit");

        // Registro de la clínica: sin sucursal, todo lo de las sucursales del usuario (el administrador ve también lo que no tiene sucursal).
        group.MapGet("/", async (IAuditQueryService service, IBranchScope scope, CancellationToken ct, DateOnly? from = null, DateOnly? to = null,
                string? @event = null, string? category = null, Guid? userId = null, string? entityType = null, string? entityId = null,
                Guid? branchId = null, string? q = null, int page = 0, int size = 20) =>
            Results.Ok(await service.QueryAsync(
                new AuditQuery(from, to, @event, category, userId, entityType, entityId, await scope.ReferenceAsync(branchId, ct), q, page,
                    size), ct)));

        group.MapGet("/catalog", () => Results.Ok(new AuditCatalogResponse(AuditEvents.All, AuditEvents.CategoryLabels)));
    }
}
