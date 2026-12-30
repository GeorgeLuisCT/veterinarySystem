using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using VetSaas.Shared.Application;

namespace VetSaas.Shared.Infrastructure.Security;

/// <summary>Clave canónica de un endpoint: «MÉTODO /ruta» sin barra final; «*» si el endpoint acepta cualquier método.</summary>
public static class EndpointCatalog
{
    public static string Key(string method, string? pattern)
    {
        string p = (pattern ?? "").TrimEnd('/');
        if (!p.StartsWith('/')) p = "/" + p;
        return $"{method.ToUpperInvariant()} {p}";
    }

    /// <summary>Todos los endpoints con ruta, uno por método HTTP.</summary>
    public static IEnumerable<(string Key, RouteEndpoint Endpoint)> Enumerate(IEnumerable<Endpoint> endpoints)
    {
        foreach (RouteEndpoint endpoint in endpoints.OfType<RouteEndpoint>())
        {
            IReadOnlyList<string>? methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods;
            if (methods is null || methods.Count == 0)
            {
                yield return (Key("*", endpoint.RoutePattern.RawText), endpoint);
                continue;
            }
            foreach (string method in methods) yield return (Key(method, endpoint.RoutePattern.RawText), endpoint);
        }
    }

    /// <summary>Regla del endpoint para este método (o la de «*»); null si no está en el mapa.</summary>
    public static EndpointAccess? Find(string method, RouteEndpoint endpoint)
    {
        string raw = endpoint.RoutePattern.RawText ?? "";
        return EndpointAccessMap.Rules.GetValueOrDefault(Key(method, raw)) ?? EndpointAccessMap.Rules.GetValueOrDefault(Key("*", raw));
    }
}

/// <summary>
/// Aplica <see cref="EndpointAccessMap"/> a cada petición (lo llama <c>TenantMiddleware</c> después de autenticar) y verifica el mapa
/// al arrancar.
/// </summary>
public static class EndpointAccessGuard
{
    public const string NoPermissionMessage = "No tienes permiso para realizar esta acción";

    /// <summary>Regla de la petición actual; null si no hay endpoint (p. ej. 405) o no es una ruta del mapa.</summary>
    public static EndpointAccess? Resolve(HttpContext context) =>
        context.GetEndpoint() is RouteEndpoint endpoint ? EndpointCatalog.Find(context.Request.Method, endpoint) : null;

    /// <summary>Lanza 401/403 si la petición no cumple la regla de su endpoint.</summary>
    public static void Enforce(HttpContext context)
    {
        // El preflight de CORS nunca lleva credenciales.
        if (HttpMethods.IsOptions(context.Request.Method)) return;
        if (context.GetEndpoint() is not RouteEndpoint endpoint) return;

        // Seguro por defecto: una ruta sin clasificar no se sirve (el arranque ya lo impide; esto es la última barrera).
        EndpointAccess access = EndpointCatalog.Find(context.Request.Method, endpoint) ?? throw new ForbiddenException();
        if (access.Kind == AccessKind.Public) return;

        ClaimsPrincipal user = context.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            // Trajo un token pero no vale (vencido, mal firmado): el frontend lo renueva con el refresh.
            if (context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                throw new CodedException(StatusCodes.Status401Unauthorized, ErrorCodes.TokenInvalid,
                    "La sesión venció. Vuelve a iniciar sesión");
            throw new UnauthorizedException();
        }

        // El panel de plataforma se protege además con su política (SuperAdmin / PlatformOwner) en cada endpoint.
        if (access.Kind == AccessKind.Platform) return;

        // Un token de plataforma no es una sesión de clínica: no entra a los datos de negocio.
        if (user.HasClaim(AppClaims.IsSuperAdmin, "true"))
            throw new ForbiddenException("Esta acción requiere una sesión de clínica");

        if (access.Kind == AccessKind.Permission && !user.HasAnyPermission(access.Permissions))
            throw new ForbiddenException(NoPermissionMessage);
    }

    /// <summary>
    /// Falla el arranque si el mapa no coincide exactamente con las rutas registradas, si nombra un permiso inexistente o si una ruta
    /// marcada como de plataforma no declara su política de autorización.
    /// </summary>
    public static void Verify(IEnumerable<Endpoint> endpoints)
    {
        List<(string Key, RouteEndpoint Endpoint)> actual = EndpointCatalog.Enumerate(endpoints).ToList();
        HashSet<string> keys = actual.Select(a => a.Key).ToHashSet(StringComparer.Ordinal);
        List<string> problems = [];

        problems.AddRange(keys.Where(k => !EndpointAccessMap.Rules.ContainsKey(k)).Order(StringComparer.Ordinal)
            .Select(k => $"Endpoint sin clasificar: {k}"));
        problems.AddRange(EndpointAccessMap.Rules.Keys.Where(k => !keys.Contains(k)).Order(StringComparer.Ordinal)
            .Select(k => $"El mapa menciona una ruta que no existe: {k}"));
        foreach ((string key, EndpointAccess access) in EndpointAccessMap.Rules)
        {
            if (access.Kind == AccessKind.Permission && access.Permissions.Count == 0)
                problems.Add($"Regla de permiso sin permisos: {key}");
            foreach (string permission in access.Permissions.Where(p => !Permissions.Exists(p)))
                problems.Add($"Permiso inexistente «{permission}» en {key}");
        }
        foreach ((string key, RouteEndpoint endpoint) in actual)
        {
            if (EndpointAccessMap.Rules.GetValueOrDefault(key) is { Kind: AccessKind.Platform }
                && !endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any())
                problems.Add($"Ruta de plataforma sin política de autorización: {key}");
        }

        if (problems.Count > 0)
            throw new InvalidOperationException(
                "El mapa de acceso (EndpointAccessMap.cs) no coincide con las rutas registradas:\n  " + string.Join("\n  ", problems));
    }
}

public static class PermissionClaims
{
    /// <summary>Permisos efectivos del usuario (unión de sus roles), separados por coma en el claim «permissions».</summary>
    public static IReadOnlySet<string> Permissions(this ClaimsPrincipal? principal)
    {
        string? raw = principal?.FindFirst(AppClaims.Permissions)?.Value;
        return string.IsNullOrEmpty(raw)
            ? new HashSet<string>()
            : raw.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
    }

    public static bool HasAnyPermission(this ClaimsPrincipal? principal, IEnumerable<string> needed)
    {
        IReadOnlySet<string> granted = principal.Permissions();
        return needed.Any(granted.Contains);
    }

    public static bool HasPermission(this ClaimsPrincipal? principal, string permission) =>
        principal.Permissions().Contains(permission);
}
