using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using VetSaas.Modules.Platform.Domain;

namespace VetSaas.Shared.Infrastructure.Security;

public static class AppClaims
{
    public const string UserId = "userId";
    public const string EmployeeId = "employeeId";
    public const string BranchId = "branchId";
    public const string Roles = "roles";
    /// <summary>Permisos efectivos (unión de los roles) separados por coma; ver Permissions y EndpointAccessMap.</summary>
    public const string Permissions = "permissions";
    public const string Email = "email";
    /// <summary>Slug de la empresa a la que pertenece la sesión.</summary>
    public const string Tenant = "tenant";
    /// <summary>Schema de PostgreSQL de la empresa (informativo: el backend lo vuelve a resolver desde el slug).</summary>
    public const string TenantSchema = "tenant_schema";
    public const string IsSuperAdmin = "is_superadmin";
    public const string AdminId = "adminId";
    /// <summary>Rol en el equipo de plataforma: OWNER o SUPPORT.</summary>
    public const string PlatformRole = "platform_role";
    /// <summary>En un token de impersonación, el correo del superadmin que lo pidió.</summary>
    public const string ImpersonatedBy = "impersonated_by";
    /// <summary>Propósito de un token que no es de sesión (p. ej. configurar el 2FA obligatorio).</summary>
    public const string Purpose = "purpose";
}

public sealed class JwtOptions
{
    public string Secret { get; set; } = "";
    /// <summary>Vida del access token (ADR 0003: 15 minutos).</summary>
    public int AccessTokenMinutes { get; set; } = 15;
    /// <summary>Vida del refresh token (ADR 0003: 30 días).</summary>
    public int RefreshTokenDays { get; set; } = 30;

    public TimeSpan AccessTokenLifetime => TimeSpan.FromMinutes(Math.Max(1, AccessTokenMinutes));
    public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(Math.Max(1, RefreshTokenDays));

    /// <summary>La clave se acepta en Base64 o como texto plano; mínimo 256 bits.</summary>
    public SymmetricSecurityKey SigningKey()
    {
        if (string.IsNullOrWhiteSpace(Secret))
            throw new InvalidOperationException("Falta la clave de firma del JWT (Jwt:Secret / JWT_SECRET).");
        byte[] key;
        try { key = Convert.FromBase64String(Secret); }
        catch (FormatException) { key = Encoding.UTF8.GetBytes(Secret); }
        if (key.Length < 32)
            throw new InvalidOperationException("La clave del JWT debe tener al menos 256 bits.");
        return new SymmetricSecurityKey(key);
    }
}

/// <summary>Datos de la sesión de un usuario de empresa que viajan en el access token.</summary>
public sealed record UserTokenClaims(
    string TenantSlug,
    string TenantSchema,
    long UserId,
    long EmployeeId,
    string Email,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions,
    long? BranchId);

/// <summary>Access token firmado y su vida en segundos.</summary>
public sealed record SignedToken(string Token, int ExpiresIn);

public interface IJwtService
{
    SignedToken CreateUserToken(UserTokenClaims claims);
    SignedToken CreateImpersonationToken(UserTokenClaims claims, string impersonatedBy);
    SignedToken CreatePlatformToken(Guid adminId, string email, PlatformRole role);
    /// <summary>Token corto (10 min) que solo sirve para configurar el 2FA obligatorio tras validar la contraseña.</summary>
    string CreateTwoFactorSetupToken(Guid adminId);
    /// <summary>Id del superadmin si el token de configuración es válido; null si no.</summary>
    Guid? ReadTwoFactorSetupToken(string? token);
}

public sealed class JwtService : IJwtService
{
    public const string TwoFactorSetupPurpose = "2fa_setup";
    private static readonly TimeSpan ImpersonationLifetime = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan TwoFactorSetupLifetime = TimeSpan.FromMinutes(10);

    private readonly JwtOptions _options;
    private readonly SigningCredentials _credentials;

    public JwtService(JwtOptions options)
    {
        _options = options;
        _credentials = new SigningCredentials(options.SigningKey(), SecurityAlgorithms.HmacSha256);
    }

    public SignedToken CreateUserToken(UserTokenClaims claims) =>
        Write(BuildUserClaims(claims), _options.AccessTokenLifetime);

    public SignedToken CreateImpersonationToken(UserTokenClaims claims, string impersonatedBy)
    {
        List<Claim> list = BuildUserClaims(claims);
        list.Add(new Claim(AppClaims.ImpersonatedBy, impersonatedBy));
        return Write(list, ImpersonationLifetime);
    }

    public SignedToken CreatePlatformToken(Guid adminId, string email, PlatformRole role) => Write(new List<Claim>
    {
        new(JwtRegisteredClaimNames.Sub, adminId.ToString()),
        new(AppClaims.Email, email),
        new(AppClaims.AdminId, adminId.ToString()),
        new(AppClaims.IsSuperAdmin, "true"),
        new(AppClaims.PlatformRole, role.ToString()),
    }, _options.AccessTokenLifetime);

    public string CreateTwoFactorSetupToken(Guid adminId) => Write(new List<Claim>
    {
        new(JwtRegisteredClaimNames.Sub, adminId.ToString()),
        new(AppClaims.Purpose, TwoFactorSetupPurpose),
    }, TwoFactorSetupLifetime).Token;

    public Guid? ReadTwoFactorSetupToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        try
        {
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            ClaimsPrincipal principal = handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = _options.SigningKey(),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
            }, out _);
            if (principal.FindFirst(AppClaims.Purpose)?.Value != TwoFactorSetupPurpose) return null;
            return Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out Guid id) ? id : null;
        }
        catch (Exception e) when (e is SecurityTokenException or ArgumentException)
        {
            return null;
        }
    }

    private static List<Claim> BuildUserClaims(UserTokenClaims c)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, c.UserId.ToString()),
            new(AppClaims.Email, c.Email),
            new(AppClaims.Tenant, c.TenantSlug),
            new(AppClaims.TenantSchema, c.TenantSchema),
            new(AppClaims.UserId, c.UserId.ToString(), ClaimValueTypes.Integer64),
            new(AppClaims.EmployeeId, c.EmployeeId.ToString(), ClaimValueTypes.Integer64),
        };
        claims.AddRange(c.Roles.Select(role => new Claim(AppClaims.Roles, role)));
        claims.Add(new Claim(AppClaims.Permissions, string.Join(',', c.Permissions)));
        if (c.BranchId is not null)
            claims.Add(new Claim(AppClaims.BranchId, c.BranchId.Value.ToString(), ClaimValueTypes.Integer64));
        return claims;
    }

    private SignedToken Write(IEnumerable<Claim> claims, TimeSpan lifetime)
    {
        DateTime now = DateTime.UtcNow;
        var token = new JwtSecurityToken(claims: claims.Append(
                new Claim(JwtRegisteredClaimNames.Jti, Convert.ToHexString(RandomNumberGenerator.GetBytes(8)))),
            notBefore: now, expires: now.Add(lifetime), signingCredentials: _credentials);
        return new SignedToken(new JwtSecurityTokenHandler().WriteToken(token), (int)lifetime.TotalSeconds);
    }
}

/// <summary>Tokens opacos (refresco, recuperación): 32 bytes aleatorios en base64url; en la base solo su SHA-256.</summary>
public static class OpaqueToken
{
    public static string New() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}

/// <summary>Política única de contraseñas (ADR 0003): 8 a 128 caracteres.</summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 128;
    public const string Message = "La contraseña debe tener entre 8 y 128 caracteres";

    public static bool IsValid(string? password) => password is { Length: >= MinLength and <= MaxLength };
}

/// <summary>Correo normalizado (trim + minúsculas), como se guarda y se compara.</summary>
public static class Emails
{
    public static string Normalize(string? email) => (email ?? "").Trim().ToLowerInvariant();

    public static bool IsValid(string? normalized)
    {
        if (normalized is null || normalized.Length is < 3 or > 160 || normalized.Contains(' ')) return false;
        int at = normalized.IndexOf('@');
        if (at <= 0 || at != normalized.LastIndexOf('@') || normalized.IndexOf('.', at) <= at + 1 || normalized.EndsWith('.'))
            return false;
        return System.Net.Mail.MailAddress.TryCreate(normalized, out var parsed)
               && string.Equals(parsed.Address, normalized, StringComparison.OrdinalIgnoreCase);
    }
}
