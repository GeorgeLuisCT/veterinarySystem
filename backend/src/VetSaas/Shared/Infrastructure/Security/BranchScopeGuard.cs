using System.Collections;
using System.Reflection;
using Microsoft.AspNetCore.Routing;

namespace VetSaas.Shared.Infrastructure.Security;

/// <summary>
/// Verificación de arranque del alcance por sucursal: todo endpoint de clínica que recibe una sucursal (parámetro de ruta o query
/// llamado <c>branchId</c>/<c>…BranchId</c>, o un cuerpo con propiedades <c>…BranchId</c>/<c>…BranchIds</c>) debe pedir
/// <see cref="IBranchScope"/> en su manejador, o figurar en <see cref="Delegated"/> con el motivo. Si no, <b>la API no arranca</b>.
/// Las rutas públicas (portal) no tienen usuario y quedan fuera.
/// </summary>
public static class BranchScopeGuard
{
    /// <summary>Endpoints cuyo alcance lo aplica el servicio (no el manejador), con el motivo.</summary>
    public static readonly IReadOnlyDictionary<string, string> Delegated = new Dictionary<string, string>
    {
        ["POST /api/auth/select-branch"] = "AuthService.SelectBranchAsync: sucursal del empleado; «Todas» con IBranchScope.CanSeeAllAsync",
        ["POST /api/clinical-services"] = "ClinicalServiceService.SyncBranchLinksAsync: las sucursales ajenas conservan su estado (403 si se pide cambiarlas)",
        ["PUT /api/clinical-services"] = "ClinicalServiceService.SyncBranchLinksAsync: las sucursales ajenas conservan su estado (403 si se pide cambiarlas)",
    };

    /// <summary>Endpoints que reciben una sucursal: clave «MÉTODO /ruta» → nombres de los parámetros o propiedades que la traen.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> BranchCarriers(IEnumerable<Endpoint> endpoints)
    {
        var result = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach ((string key, RouteEndpoint endpoint) in EndpointCatalog.Enumerate(endpoints))
        {
            if (endpoint.Metadata.GetMetadata<MethodInfo>() is not { } handler) continue;
            var found = new List<string>();
            foreach (ParameterInfo p in handler.GetParameters())
            {
                if (IsBranchName(p.Name) && IsIdType(p.ParameterType)) found.Add(p.Name!);
                else if (IsBody(p.ParameterType)) found.AddRange(BranchProperties(p.ParameterType, p.Name!, 0));
            }
            if (found.Count > 0) result[key] = found;
        }
        return result;
    }

    /// <summary>¿El manejador del endpoint pide el servicio de alcance?</summary>
    public static bool UsesScope(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<MethodInfo>()?.GetParameters().Any(p => p.ParameterType == typeof(IBranchScope)) == true;

    public static void Verify(IEnumerable<Endpoint> endpoints)
    {
        List<(string Key, RouteEndpoint Endpoint)> all = EndpointCatalog.Enumerate(endpoints).ToList();
        IReadOnlyDictionary<string, IReadOnlyList<string>> carriers = BranchCarriers(all.Select(a => a.Endpoint));
        var keys = all.Select(a => a.Key).ToHashSet(StringComparer.Ordinal);
        List<string> problems = [];
        foreach ((string key, RouteEndpoint endpoint) in all)
        {
            if (!carriers.TryGetValue(key, out IReadOnlyList<string>? fields)) continue;
            if (EndpointCatalog.Find(MethodOf(key), endpoint) is { Kind: AccessKind.Public }) continue;
            if (UsesScope(endpoint) || Delegated.ContainsKey(key)) continue;
            problems.Add($"{key} recibe sucursal ({string.Join(", ", fields)}) sin pasar por IBranchScope");
        }
        problems.AddRange(Delegated.Keys.Where(k => !keys.Contains(k)).Select(k => $"BranchScopeGuard.Delegated nombra una ruta que no existe: {k}"));
        if (problems.Count > 0)
            throw new InvalidOperationException(
                "Alcance por sucursal (BranchScopeGuard): toda sucursal pedida pasa por IBranchScope:\n  " + string.Join("\n  ", problems));
    }

    private static string MethodOf(string key) => key[..key.IndexOf(' ')];

    private static bool IsBranchName(string? name) =>
        name is not null && (name.Equals("branchId", StringComparison.OrdinalIgnoreCase)
                             || name.EndsWith("BranchId", StringComparison.Ordinal)
                             || name.EndsWith("BranchIds", StringComparison.Ordinal));

    private static bool IsIdType(Type t)
    {
        Type u = Nullable.GetUnderlyingType(t) ?? t;
        return u == typeof(Guid) || ElementType(u) == typeof(Guid);
    }

    private static Type? ElementType(Type t) =>
        t == typeof(string) ? null
        : t.IsArray ? t.GetElementType()
        : typeof(IEnumerable).IsAssignableFrom(t) && t.IsGenericType ? t.GetGenericArguments()[0]
        : null;

    /// <summary>Tipos de cuerpo: clases y records del proyecto (no servicios, ni tipos del framework).</summary>
    private static bool IsBody(Type t) =>
        t.IsClass && t != typeof(string) && t.Namespace?.StartsWith("VetSaas.Modules", StringComparison.Ordinal) == true
        && !t.IsInterface && !t.IsAbstract;

    private static IEnumerable<string> BranchProperties(Type type, string path, int depth)
    {
        if (depth > 2) yield break;
        foreach (PropertyInfo prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (IsBranchName(prop.Name) && IsIdType(prop.PropertyType))
            {
                yield return $"{path}.{prop.Name}";
                continue;
            }
            Type inner = ElementType(prop.PropertyType) ?? prop.PropertyType;
            if (IsBody(inner))
                foreach (string nested in BranchProperties(inner, $"{path}.{prop.Name}", depth + 1)) yield return nested;
        }
    }
}
