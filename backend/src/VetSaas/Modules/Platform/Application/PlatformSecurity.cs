using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Json;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Modules.Platform.Application;

/// <summary>
/// Marcas de tiempo UTC con <see cref="DateTimeKind.Unspecified"/> para las columnas <c>timestamp without time zone</c>
/// del contexto de plataforma (Npgsql 6+ rechaza escribir <see cref="DateTimeKind.Utc"/> en ese tipo).
/// </summary>
public static class PlatformTime
{
    public static DateTime UtcNow() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    /// <summary>UTC truncado al segundo exacto (alineado con el claim <c>nbf</c> del JWT, que va en segundos).</summary>
    public static DateTime UtcNowSeconds()
    {
        DateTime now = DateTime.UtcNow;
        return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, DateTimeKind.Unspecified);
    }

    public static DateTime AsUnspecified(DateTime value) =>
        DateTime.SpecifyKind(value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value, DateTimeKind.Unspecified);
}

/// <summary>TOTP (RFC 6238: SHA-1, 6 dígitos, 30 s), compatible con Google Authenticator/Authy, y cifrado del secreto en reposo.</summary>
public sealed class TotpService
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private readonly IConfiguration _configuration;

    public TotpService(IConfiguration configuration) => _configuration = configuration;

    public static string GenerateSecret() => Base32(RandomNumberGenerator.GetBytes(20));

    public static string BuildUri(string email, string secret) =>
        $"otpauth://totp/Gaedet%20Vet%20Admin:{Uri.EscapeDataString(email)}?secret={secret}&issuer=Gaedet%20Vet%20Admin&digits=6&period=30";

    /// <summary>Acepta el paso actual y ±1 (tolerancia a desfase de reloj).</summary>
    public static bool Verify(string secret, string? code)
    {
        string c = code?.Trim() ?? "";
        if (c.Length != 6 || !c.All(char.IsDigit)) return false;
        byte[] key = FromBase32(secret);
        long step = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        for (long s = step - 1; s <= step + 1; s++)
            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Compute(key, s)), Encoding.ASCII.GetBytes(c)))
                return true;
        return false;
    }

    public static string Compute(byte[] key, long step)
    {
        byte[] counter = BitConverter.GetBytes(step);
        if (BitConverter.IsLittleEndian) Array.Reverse(counter);
        byte[] hash = HMACSHA1.HashData(key, counter);
        int offset = hash[^1] & 0x0F;
        int bin = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (bin % 1_000_000).ToString("D6");
    }

    /// <summary>Cifra el secreto con AES-GCM (clave derivada de Jwt:Secret: rotar ese secreto invalida los 2FA).</summary>
    public string Protect(string plain)
    {
        byte[] nonce = RandomNumberGenerator.GetBytes(12), data = Encoding.UTF8.GetBytes(plain);
        byte[] cipher = new byte[data.Length], tag = new byte[16];
        using var aes = new AesGcm(Key(), 16);
        aes.Encrypt(nonce, data, cipher, tag);
        return Convert.ToBase64String([.. nonce, .. tag, .. cipher]);
    }

    public string Unprotect(string protectedValue)
    {
        byte[] all = Convert.FromBase64String(protectedValue);
        byte[] nonce = all[..12], tag = all[12..28], cipher = all[28..], plain = new byte[cipher.Length];
        using var aes = new AesGcm(Key(), 16);
        aes.Decrypt(nonce, cipher, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }

    private byte[] Key() => SHA256.HashData(Encoding.UTF8.GetBytes("totp-v1:" +
        (_configuration["Jwt:Secret"] ?? throw new InvalidOperationException("Falta Jwt:Secret"))));

    private static string Base32(byte[] data)
    {
        var sb = new StringBuilder();
        int buffer = 0, bits = 0;
        foreach (byte b in data)
        {
            buffer = (buffer << 8) | b; bits += 8;
            while (bits >= 5) { sb.Append(Alphabet[(buffer >> (bits - 5)) & 31]); bits -= 5; }
        }
        if (bits > 0) sb.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        return sb.ToString();
    }

    private static byte[] FromBase32(string s)
    {
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (char c in s.TrimEnd('=').ToUpperInvariant())
        {
            buffer = (buffer << 5) | Alphabet.IndexOf(c); bits += 5;
            if (bits >= 8) { bytes.Add((byte)((buffer >> (bits - 8)) & 0xFF)); bits -= 8; }
        }
        return [.. bytes];
    }
}

/// <summary>Quién hace la petición en el panel de plataforma (del token) y desde qué IP.</summary>
public interface IPlatformActor
{
    Guid AdminId { get; }
    string Email { get; }
    PlatformRole Role { get; }
    string? IpAddress { get; }
}

public sealed class PlatformActor : IPlatformActor
{
    private readonly IHttpContextAccessor _http;

    public PlatformActor(IHttpContextAccessor http) => _http = http;

    private ClaimsPrincipal User => _http.HttpContext?.User ?? new ClaimsPrincipal();

    public Guid AdminId => Guid.TryParse(User.FindFirst(AppClaims.AdminId)?.Value, out Guid id)
        ? id : throw new UnauthorizedException("No se pudo autenticar la solicitud");

    public string Email => User.FindFirst(AppClaims.Email)?.Value ?? "";

    public PlatformRole Role => Enum.TryParse(User.FindFirst(AppClaims.PlatformRole)?.Value, out PlatformRole r) ? r : PlatformRole.SUPPORT;

    public string? IpAddress => _http.HttpContext?.Connection.RemoteIpAddress?.ToString();
}

public sealed record PlatformAuditLogResponse(Guid Id, DateTime CreatedAt, string ActorEmail, string Action, string TargetType,
    string? TargetId, Guid? TenantId, string? TenantName, string Summary, JsonElement? Metadata, string? IpAddress);

public sealed record PagedResponse<T>(List<T> Items, int Total, int Page, int PageSize);

public interface IPlatformAuditService
{
    Task LogAsync(string action, string targetType, string? targetId, Guid? tenantId, string summary, object? metadata = null,
        CancellationToken ct = default);

    Task LogAsAsync(Guid? actorId, string actorEmail, string action, string targetType, string? targetId, Guid? tenantId,
        string summary, object? metadata = null, CancellationToken ct = default);

    Task<PagedResponse<PlatformAuditLogResponse>> QueryAsync(Guid? tenantId, string? action, string? actor, DateTime? from,
        DateTime? to, int page, int pageSize, CancellationToken ct = default);
}

public sealed class PlatformAuditService : IPlatformAuditService
{
    private readonly PlatformDbContext _db;
    private readonly IHttpContextAccessor _http;

    public PlatformAuditService(PlatformDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    public Task LogAsync(string action, string targetType, string? targetId, Guid? tenantId, string summary,
        object? metadata = null, CancellationToken ct = default)
    {
        ClaimsPrincipal? user = _http.HttpContext?.User;
        Guid? actorId = Guid.TryParse(user?.FindFirst(AppClaims.AdminId)?.Value, out Guid id) ? id : null;
        string actorEmail = user?.FindFirst(AppClaims.Email)?.Value ?? "sistema";
        return LogAsAsync(actorId, actorEmail, action, targetType, targetId, tenantId, summary, metadata, ct);
    }

    public async Task LogAsAsync(Guid? actorId, string actorEmail, string action, string targetType, string? targetId,
        Guid? tenantId, string summary, object? metadata = null, CancellationToken ct = default)
    {
        _db.AuditLogs.Add(new PlatformAuditLog
        {
            ActorId = actorId,
            ActorEmail = actorEmail,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            TenantId = tenantId,
            Summary = summary.Length > 500 ? summary[..500] : summary,
            Metadata = metadata is null ? null : JsonSerializer.Serialize(metadata, JsonSetup.Options),
            IpAddress = _http.HttpContext?.Connection.RemoteIpAddress?.ToString(),
            CreatedAt = PlatformTime.UtcNow(),
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<PagedResponse<PlatformAuditLogResponse>> QueryAsync(Guid? tenantId, string? action, string? actor,
        DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        IQueryable<PlatformAuditLog> q = _db.AuditLogs.AsNoTracking();
        if (tenantId is not null) q = q.Where(a => a.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(action)) q = q.Where(a => a.Action.StartsWith(action.Trim()));
        if (!string.IsNullOrWhiteSpace(actor)) q = q.Where(a => EF.Functions.ILike(a.ActorEmail, $"%{actor.Trim()}%"));
        if (from is not null)
        {
            DateTime fromVal = PlatformTime.AsUnspecified(from.Value);
            q = q.Where(a => a.CreatedAt >= fromVal);
        }
        if (to is not null)
        {
            DateTime toExclusive = PlatformTime.AsUnspecified(to.Value).AddDays(1);
            q = q.Where(a => a.CreatedAt < toExclusive);
        }

        int total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(a => a.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .GroupJoin(_db.Tenants, a => a.TenantId, t => t.Id, (a, ts) => new { a, ts })
            .SelectMany(x => x.ts.DefaultIfEmpty(), (x, t) => new { x.a, TenantName = t == null ? null : t.Name })
            .ToListAsync(ct);

        return new PagedResponse<PlatformAuditLogResponse>(rows.Select(r => new PlatformAuditLogResponse(
            r.a.Id, r.a.CreatedAt, r.a.ActorEmail, r.a.Action, r.a.TargetType, r.a.TargetId, r.a.TenantId, r.TenantName,
            r.a.Summary, r.a.Metadata is null ? null : JsonDocument.Parse(r.a.Metadata).RootElement.Clone(), r.a.IpAddress)).ToList(),
            total, page, pageSize);
    }
}

/// <summary>
/// Convierte los rechazos de políticas de plataforma en respuestas JSON con código estable
/// (<c>not_superadmin</c> y <c>platform_owner_only</c>), manteniendo el mismo formato que <see cref="VetSaas.Shared.Middlewares.ExceptionMiddleware"/>.
/// </summary>
public sealed class PlatformAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _fallback = new();

    public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Challenged)
            throw new UnauthorizedException();

        if (authorizeResult.Forbidden)
        {
            bool requiresSuperAdmin = policy.Requirements.OfType<ClaimsAuthorizationRequirement>()
                .Any(r => r.ClaimType == AppClaims.IsSuperAdmin);
            bool requiresOwner = policy.Requirements.OfType<ClaimsAuthorizationRequirement>()
                .Any(r => r.ClaimType == AppClaims.PlatformRole);

            if (requiresSuperAdmin && !context.User.HasClaim(AppClaims.IsSuperAdmin, "true"))
                throw new CodedException(StatusCodes.Status403Forbidden, ErrorCodes.NotSuperAdmin,
                    "Esta acción requiere permisos de superadministrador");

            if (requiresOwner)
                throw new CodedException(StatusCodes.Status403Forbidden, ErrorCodes.PlatformOwnerOnly,
                    "Solo un dueño de plataforma puede realizar esta acción");
            throw new ForbiddenException();
        }

        return _fallback.HandleAsync(next, context, policy, authorizeResult);
    }
}
