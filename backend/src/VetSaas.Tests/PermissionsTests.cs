using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Tests;

/// <summary>Mapa central de acceso por endpoint, roles editables y permisos efectivos (ADR 0003 §6).</summary>
[Collection(ApiCollection.Name)]
public sealed partial class PermissionsTests
{
    private readonly ApiFixture _api;

    public PermissionsTests(ApiFixture api)
    {
        _api = api;
        _api.ResetLimiter();
    }

    private List<(string Key, RouteEndpoint Endpoint)> AllEndpoints() => EndpointCatalog
        .Enumerate(_api.Services.GetRequiredService<EndpointDataSource>().Endpoints).ToList();

    [Fact]
    public void Cada_endpoint_registrado_esta_clasificado_y_el_mapa_no_sobra()
    {
        List<(string Key, RouteEndpoint Endpoint)> endpoints = AllEndpoints();
        Assert.True(endpoints.Count > 300, $"se esperaban todas las rutas, llegaron {endpoints.Count}");
        HashSet<string> keys = endpoints.Select(e => e.Key).ToHashSet();
        Assert.Empty(keys.Where(k => !EndpointAccessMap.Rules.ContainsKey(k)));
        Assert.Empty(EndpointAccessMap.Rules.Keys.Where(k => !keys.Contains(k)));
        Assert.All(EndpointAccessMap.Rules.Values.SelectMany(r => r.Permissions), p => Assert.True(Permissions.Exists(p), p));
        // Lo de negocio no queda «público» por descuido: público solo lo que de verdad no lleva sesión.
        Regex publicAllowed = PublicRoutes();
        Assert.Empty(EndpointAccessMap.Rules.Where(r => r.Value.Kind == AccessKind.Public && !publicAllowed.IsMatch(r.Key)).Select(r => r.Key));
    }

    [GeneratedRegex(@"^\S+ (/health|/api/health|/api/auth/|/api/platform/auth/|/api/public/|/api/document-types$|/api/\{\*\*path\})")]
    private static partial Regex PublicRoutes();

    [Fact]
    public void La_verificacion_de_arranque_falla_si_falta_un_endpoint()
    {
        var builder = new RouteEndpointBuilder(_ => Task.CompletedTask, RoutePatternFactory.Parse("/api/no-clasificado"), 0);
        builder.Metadata.Add(new HttpMethodMetadata(["GET"]));
        IEnumerable<Endpoint> endpoints = AllEndpoints().Select(e => (Endpoint)e.Endpoint).Distinct().Append(builder.Build());

        var error = Assert.Throws<InvalidOperationException>(() => EndpointAccessGuard.Verify(endpoints));
        Assert.Contains("Endpoint sin clasificar: GET /api/no-clasificado", error.Message);
        // Con las rutas reales no falla (es lo que corre al arrancar).
        EndpointAccessGuard.Verify(AllEndpoints().Select(e => (Endpoint)e.Endpoint).Distinct());
    }

    /// <summary>Recorre TODAS las rutas: sin sesión, solo las públicas pasan del control de acceso.</summary>
    [Fact]
    public async Task Sin_sesion_toda_ruta_no_publica_responde_401()
    {
        List<string> failures = [];
        foreach ((string key, RouteEndpoint _) in AllEndpoints())
        {
            EndpointAccess access = EndpointAccessMap.Rules[key];
            if (access.Kind == AccessKind.Public) continue;
            (HttpMethod method, string url) = Concrete(key);
            var (response, body) = await _api.SendAsync(ApiFixture.Request(method, url, body: method == HttpMethod.Get ? null : new { }));
            if (response.StatusCode != HttpStatusCode.Unauthorized || body.GetProperty("code").GetString() != "UNAUTHENTICATED")
                failures.Add($"{key} → {(int)response.StatusCode}");
        }
        Assert.Empty(failures);
    }

    /// <summary>Recorre TODAS las rutas con permiso: un usuario cuyo rol no tiene permisos recibe 403 FORBIDDEN en cada una.</summary>
    [Fact]
    public async Task Un_rol_sin_permisos_recibe_403_en_toda_ruta_con_permiso()
    {
        string admin = await _api.LoginAsync();
        var (created, role) = await _api.PostAsync("/api/roles", new { name = "Sin permisos " + Guid.NewGuid().ToString("N")[..6], permissions = Array.Empty<string>() },
            bearer: admin);
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        string email = await _api.CreateUserAsync(admin, role.GetProperty("code").GetString()!);
        string token = await _api.LoginAsync(email, TestSupport.UserPassword);

        List<string> failures = [];
        foreach ((string key, RouteEndpoint _) in AllEndpoints())
        {
            if (EndpointAccessMap.Rules[key].Kind != AccessKind.Permission) continue;
            (HttpMethod method, string url) = Concrete(key);
            var (response, body) = await _api.SendAsync(ApiFixture.Request(method, url, body: method == HttpMethod.Get ? null : new { },
                bearer: token));
            if (response.StatusCode != HttpStatusCode.Forbidden || body.GetProperty("code").GetString() != "FORBIDDEN")
                failures.Add($"{key} → {(int)response.StatusCode}");
        }
        Assert.Empty(failures);
    }

    [Fact]
    public async Task Rol_semilla_conserva_lo_que_podia_hacer_y_no_mas()
    {
        string admin = await _api.LoginAsync();
        string email = await _api.CreateUserAsync(admin, SystemRoles.Cashier);
        string cashier = await _api.LoginAsync(email, TestSupport.UserPassword);

        await _api.GetAsync("/api/sales", cashier);
        await _api.GetAsync("/api/treasury-accounts", cashier);
        await _api.GetAsync("/api/customers/list?active=true&page=0&size=5", cashier);
        await _api.GetAsync("/api/cash-sessions/history", cashier, HttpStatusCode.Forbidden);
        await _api.GetAsync("/api/accounts-payable", cashier, HttpStatusCode.Forbidden);
        await _api.GetAsync("/api/audit-logs", cashier, HttpStatusCode.Forbidden);
        await _api.GetAsync("/api/user/list?active=true", cashier, HttpStatusCode.Forbidden);

        JsonElement me = await _api.GetAsync("/api/auth/me", cashier);
        List<string> permissions = me.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()!).ToList();
        Assert.Equal(SystemRoles.Find(SystemRoles.Cashier)!.Permissions.Order(), permissions.Order());
    }

    [Fact]
    public async Task Rol_propio_editable_da_y_quita_permisos()
    {
        string admin = await _api.LoginAsync();
        var (created, role) = await _api.PostAsync("/api/roles",
            new { name = "Consulta clientes " + Guid.NewGuid().ToString("N")[..6], permissions = new[] { Permissions.CustomersView } },
            bearer: admin);
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Assert.StartsWith("ROLE_X_", role.GetProperty("code").GetString());
        string email = await _api.CreateUserAsync(admin, role.GetProperty("code").GetString()!);
        string user = await _api.LoginAsync(email, TestSupport.UserPassword);

        await _api.GetAsync("/api/customers/list?active=true&page=0&size=5", user);
        var (denied, deniedBody) = await _api.PostAsync("/api/customers/create",
            new { name = "X", documentTypeId = 1, documentNumber = "1" }, bearer: user);
        AuthFlowTests.AssertError(denied, deniedBody, HttpStatusCode.Forbidden, "FORBIDDEN");

        // Se le agrega «customers.manage»: vale desde el siguiente token (refresh o nuevo login).
        long roleId = role.GetProperty("id").GetInt64();
        var (updated, _) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/roles/{roleId}",
            new { name = role.GetProperty("name").GetString(), permissions = new[] { Permissions.CustomersView, Permissions.CustomersManage } },
            bearer: admin));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        user = await _api.LoginAsync(email, TestSupport.UserPassword);
        JsonElement me = await _api.GetAsync("/api/auth/me", user);
        Assert.Contains(Permissions.CustomersManage, me.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()));

        // Permiso inexistente: 400 con el campo.
        var (bad, badBody) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/roles/{roleId}",
            new { name = "Otro", permissions = new[] { "no.existe" } }, bearer: admin));
        AuthFlowTests.AssertError(bad, badBody, HttpStatusCode.BadRequest, "VALIDATION_ERROR");

        // Con usuarios asignados no se elimina; el administrador no se edita.
        var (inUse, inUseBody) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Delete, $"/api/roles/{roleId}", bearer: admin));
        AuthFlowTests.AssertError(inUse, inUseBody, (HttpStatusCode)422, "BUSINESS_RULE");
        JsonElement roles = await _api.GetAsync("/api/roles", admin);
        long adminRoleId = roles.EnumerateArray().First(r => r.GetProperty("code").GetString() == SystemRoles.Admin).GetProperty("id").GetInt64();
        var (locked, lockedBody) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/roles/{adminRoleId}",
            new { name = "Administrador", permissions = Array.Empty<string>() }, bearer: admin));
        AuthFlowTests.AssertError(locked, lockedBody, (HttpStatusCode)422, "BUSINESS_RULE");
    }

    [Fact]
    public async Task El_administrador_tiene_todos_los_permisos_en_el_token()
    {
        string admin = await _api.LoginAsync();
        JsonElement me = await _api.GetAsync("/api/auth/me", admin);
        Assert.Equal(Permissions.All.Select(p => p.Code).Order(),
            me.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()!).Order());
        JsonElement catalog = await _api.GetAsync("/api/roles/permissions", admin);
        Assert.Equal(Permissions.All.Count, catalog.EnumerateArray().Sum(g => g.GetProperty("permissions").GetArrayLength()));
    }

    [Fact]
    public async Task Un_token_de_plataforma_no_entra_a_datos_de_clinica()
    {
        // El superadmin sin impersonar no tiene clínica: una ruta de negocio responde 403 aunque el token sea válido.
        var (response, body) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Get, "/api/customers/list",
            bearer: PlatformTokenForTests()));
        AuthFlowTests.AssertError(response, body, HttpStatusCode.Forbidden, "FORBIDDEN");
    }

    private string PlatformTokenForTests() => _api.Services.GetRequiredService<IJwtService>()
        .CreatePlatformToken(Guid.NewGuid(), ApiFixture.SuperEmail, VetSaas.Modules.Platform.Domain.PlatformRole.SUPPORT).Token;

    /// <summary>Ruta concreta para una plantilla: {id:long} → 1, {**slug} → nada, {key} → x.</summary>
    private static (HttpMethod, string) Concrete(string key)
    {
        string[] parts = key.Split(' ', 2);
        string method = parts[0] == "*" ? "POST" : parts[0];
        string url = TemplateParams().Replace(parts[1], m => m.Value.Contains("**") ? "" : m.Value.Contains(":guid")
            ? Guid.Empty.ToString() : m.Value.Contains(":long") ? "1" : "x");
        return (new HttpMethod(method), url.TrimEnd('/'));
    }

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex TemplateParams();
}
