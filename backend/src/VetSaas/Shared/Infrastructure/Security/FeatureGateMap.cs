using Microsoft.AspNetCore.Routing;
using VetSaas.Modules.Billing.Application;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Shared.Infrastructure.Security;

/// <summary>
/// Regla de bloqueo por módulo contratado.
/// <see cref="ReadableWhenOff"/>: si es true, los GET siguen permitidos sin el módulo (para consultar lo ya registrado);
/// si es false (reportes avanzados, citas en línea), también se bloquean.
/// </summary>
public sealed record FeatureGate(
    string Feature,
    string Label,
    string Pattern,
    bool ReadableWhenOff,
    string? Method = null);

/// <summary>
/// Mapa único de rutas protegidas por módulos extra. Responde 403 <c>feature_not_enabled</c> si la clínica no lo tiene.
/// Cada regla se verifica al arrancar en <see cref="FeatureGateGuard"/>: si una regla no cubre ninguna ruta real, la API no arranca.
/// </summary>
public static class FeatureGateMap
{
    public static readonly IReadOnlyList<FeatureGate> Gates =
    [
        // Veterinaria de campo
        new(FeatureKeys.Fieldwork, "Veterinaria de campo", "/api/fieldwork/**", ReadableWhenOff: true),
        new(FeatureKeys.Fieldwork, "Veterinaria de campo", "/api/farms/**", ReadableWhenOff: true),
        new(FeatureKeys.Fieldwork, "Veterinaria de campo", "/api/geo-zones/**", ReadableWhenOff: true),

        // Peluquería
        new(FeatureKeys.Grooming, "Peluquería", "/api/grooming-sessions/**", ReadableWhenOff: true),

        // Hospitalización y quirófano
        new(FeatureKeys.Hospitalization, "Hospitalización y quirófano", "/api/hospitalizations/**", ReadableWhenOff: true),
        new(FeatureKeys.Hospitalization, "Hospitalización y quirófano", "/api/cages/**", ReadableWhenOff: true),
        new(FeatureKeys.Hospitalization, "Hospitalización y quirófano", "/api/surgical-reports/**", ReadableWhenOff: true),

        // Laboratorio
        new(FeatureKeys.Laboratory, "Laboratorio", "/api/laboratory-requests/**", ReadableWhenOff: true),
        new(FeatureKeys.Laboratory, "Laboratorio", "/api/laboratory-tests/**", ReadableWhenOff: true),

        // Reportes avanzados (solo lectura: nunca permitido sin el módulo)
        new(FeatureKeys.AdvancedReports, "Reportes avanzados", "/api/reports/**", ReadableWhenOff: false),

        // Citas en línea del portal público (solo POST de reserva)
        new(FeatureKeys.OnlineBooking, "Citas en línea", "/api/public/appointments/**", ReadableWhenOff: false, Method: "POST"),
    ];

    /// <summary>Devuelve la regla del módulo para la petición, o null si pertenece al plan base.</summary>
    public static FeatureGate? Find(string method, string path)
    {
        foreach (FeatureGate gate in Gates)
        {
            if (gate.Method is not null && !string.Equals(gate.Method, method, StringComparison.OrdinalIgnoreCase))
                continue;
            if (RoutePatterns.AntMatch(gate.Pattern, path))
                return gate;
        }
        return null;
    }

    public static bool IsBlockedWhenDisabled(FeatureGate gate, string method) =>
        !(gate.ReadableWhenOff && HttpMethods.IsGet(method));
}

/// <summary>
/// Evalúa <see cref="FeatureGateMap"/> después de autenticar y resolver la empresa (tanto rutas con sesión como
/// rutas públicas con empresa resuelta, p. ej. POST /api/public/appointments/request).
/// </summary>
public sealed class FeatureGateMiddleware
{
    private readonly RequestDelegate _next;

    public FeatureGateMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext, IEntitlementService entitlements)
    {
        if (!HttpMethods.IsOptions(context.Request.Method) && tenantContext.HasTenant)
        {
            string method = context.Request.Method;
            string path = context.Request.Path.Value ?? "/";
            FeatureGate? gate = FeatureGateMap.Find(method, path);
            if (gate is not null
                && FeatureGateMap.IsBlockedWhenDisabled(gate, method)
                && !await entitlements.HasFeatureAsync(tenantContext.Current!.Id, gate.Feature, context.RequestAborted))
            {
                throw new CodedException(StatusCodes.Status403Forbidden, ErrorCodes.FeatureNotEnabled,
                    $"El módulo «{gate.Label}» no está activo en tu plan. Puedes activarlo en Plan y facturación.");
            }
        }

        await _next(context);
    }
}

/// <summary>
/// Comprueba al arrancar que todas las reglas de <see cref="FeatureGateMap"/> cubran al menos un endpoint real.
/// Evita rutas obsoletas o mal escritas en el mapa de módulos.
/// </summary>
public static class FeatureGateGuard
{
    public static void Verify(IEnumerable<Endpoint> endpoints)
    {
        List<(string Pattern, IReadOnlyList<string>? Methods)> routes = [];
        foreach (Endpoint endpoint in endpoints)
        {
            if (endpoint is not RouteEndpoint route) continue;
            string? raw = route.RoutePattern.RawText;
            if (string.IsNullOrWhiteSpace(raw) || raw.Equals("/api/{**path}", StringComparison.Ordinal))
                continue;

            string normalized = raw.StartsWith('/') ? raw : "/" + raw;
            IReadOnlyList<string>? methods = route.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods;
            routes.Add((normalized, methods));
        }

        List<string> problems = [];
        foreach (FeatureGate gate in FeatureGateMap.Gates)
        {
            bool covered = routes.Any(r =>
                RoutePatterns.AntMatch(gate.Pattern, r.Pattern)
                && (gate.Method is null
                    || r.Methods is null
                    || r.Methods.Count == 0
                    || r.Methods.Any(m => string.Equals(m, gate.Method, StringComparison.OrdinalIgnoreCase))));

            if (!covered)
            {
                string methodPrefix = gate.Method is null ? "" : gate.Method + " ";
                problems.Add($"El módulo «{gate.Feature}» no cubre ninguna ruta registrada: {methodPrefix}{gate.Pattern}");
            }
        }

        if (problems.Count > 0)
        {
            throw new InvalidOperationException(
                "El mapa de módulos (FeatureGateMap.cs) tiene reglas que no coinciden con ningún endpoint:\n  "
                + string.Join("\n  ", problems));
        }
    }
}

public static class RoutePatterns
{
    /// <summary>Coincidencia estilo Ant: «*» es un segmento, «**» al final es cualquier resto (incluido ninguno).</summary>
    public static bool AntMatch(string pattern, string path)
    {
        string[] patternSegments = pattern.Split('/', StringSplitOptions.RemoveEmptyEntries);
        string[] pathSegments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < patternSegments.Length; i++)
        {
            if (patternSegments[i] == "**") return true;
            if (i >= pathSegments.Length) return false;
            if (patternSegments[i] != "*" && !string.Equals(patternSegments[i], pathSegments[i], StringComparison.Ordinal))
                return false;
        }
        return patternSegments.Length == pathSegments.Length;
    }
}
