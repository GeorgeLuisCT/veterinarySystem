using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Tests;

/// <summary>
/// Alcance por sucursal (<see cref="IBranchScope"/>): una sucursal pedida debe ser del usuario; «Todas» solo con más de una y el
/// permiso de la vista consolidada, y devuelve solo sus sucursales; el administrador abarca toda la clínica.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed partial class BranchScopeTests
{
    private readonly ApiFixture _api;

    public BranchScopeTests(ApiFixture api)
    {
        _api = api;
        _api.ResetLimiter();
    }

    private sealed record Setup(string Admin, Guid A, Guid B, Guid C);

    private async Task<Setup> SetupAsync()
    {
        string admin = await _api.LoginAsync();
        List<Guid> branches = await _api.BranchesAsync(admin, 3);
        return new Setup(admin, branches[0], branches[1], branches[2]);
    }

    // La prueba gratis admite 20 usuarios activos en la clínica compartida por todas las pruebas: un usuario por rol y sedes.
    private static readonly Dictionary<string, string> Users = new();
    private static readonly SemaphoreSlim UsersLock = new(1, 1);
    private static string? _almostAllRole;

    /// <summary>
    /// Usuario con el rol y las sucursales dadas (se crea una sola vez por combinación; sus datos no se modifican en las pruebas);
    /// devuelve el token (ya con sucursal si tiene una sola).
    /// </summary>
    private async Task<string> UserAsync(string admin, string role, params Guid[] branchIds)
    {
        string key = role + "|" + string.Join(",", branchIds.Order());
        await UsersLock.WaitAsync();
        try
        {
            if (!Users.TryGetValue(key, out string? token)) Users[key] = token = await NewUserAsync(admin, role, branchIds);
            return token;
        }
        finally
        {
            UsersLock.Release();
        }
    }

    /// <summary>Rol con todos los permisos salvo administrar sucursales (uno para toda la corrida).</summary>
    private async Task<string> AlmostAllRoleAsync(string admin)
    {
        if (_almostAllRole is not null) return _almostAllRole;
        var (created, role) = await _api.PostAsync("/api/roles", new
        {
            name = "Casi todo " + Guid.NewGuid().ToString("N")[..6],
            permissions = Permissions.All.Select(p => p.Code).Where(c => c != Permissions.BranchesManage).ToArray(),
        }, bearer: admin);
        Assert.True(created.StatusCode == HttpStatusCode.OK, role.ToString());
        return _almostAllRole = role.GetProperty("code").GetString()!;
    }

    private async Task<string> NewUserAsync(string admin, string role, Guid[] branchIds)
    {
        string suffix = Guid.NewGuid().ToString("N")[..8];
        string email = $"s{suffix}@clinica-a.pe";
        var (er, employee) = await _api.PostAsync("/api/employees/create", new
        {
            firstName = "Alcance", lastName = suffix, email = $"es{suffix}@clinica-a.pe", phoneNumber = "999000333", burden = "Pruebas",
            branchIds,
        }, bearer: admin);
        Assert.True(er.StatusCode == HttpStatusCode.OK, employee.ToString());
        var (ur, user) = await _api.PostAsync("/api/admin/register", new
        {
            email, password = TestSupport.UserPassword, roles = new[] { role }, employeeId = employee.GetProperty("id").GetGuid(),
        }, bearer: admin);
        Assert.True(ur.StatusCode == HttpStatusCode.OK, user.ToString());
        return await _api.LoginAsync(email, TestSupport.UserPassword);
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(HttpMethod method, string url, string token, object? body = null)
    {
        var (response, json) = await _api.SendAsync(ApiFixture.Request(method, url, body, bearer: token));
        return (response.StatusCode, json);
    }

    private static void AssertForeign((HttpStatusCode Status, JsonElement Body) r, string what)
    {
        Assert.True(r.Status == HttpStatusCode.Forbidden, $"{what}: {(int)r.Status} {r.Body}");
        Assert.Equal("FORBIDDEN", r.Body.GetProperty("code").GetString());
    }

    private async Task<string> CageAsync(string admin, Guid branch)
    {
        string name = "Jaula " + Guid.NewGuid().ToString("N")[..8];
        var (response, body) = await _api.PostAsync("/api/cages", new { name, size = "MEDIUM", branchId = branch }, bearer: admin);
        Assert.True(response.StatusCode == HttpStatusCode.Created, body.ToString());
        return name;
    }

    private static List<string> Names(JsonElement page) =>
        page.GetProperty("content").EnumerateArray().Select(c => c.GetProperty("name").GetString()!).ToList();

    private const string Nil = "00000000-0000-0000-0000-000000000000";

    [Fact]
    public async Task Usuario_de_una_sede_que_pide_otra_recibe_403_al_leer_y_al_escribir()
    {
        Setup s = await SetupAsync();
        string manager = await UserAsync(s.Admin, SystemRoles.Manager, s.A);

        // Lectura: su sede sí, la ajena no; «Todas» tampoco (tiene una sola).
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, $"/api/sales?branchId={s.A}", manager)).Status);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/sales", manager)).Status);
        AssertForeign(await SendAsync(HttpMethod.Get, $"/api/sales?branchId={s.B}", manager), "ventas de otra sede");
        AssertForeign(await SendAsync(HttpMethod.Get, $"/api/cash-sessions/history?branchId={s.B}", manager), "caja de otra sede");
        AssertForeign(await SendAsync(HttpMethod.Get, $"/api/cash-sessions/active?branchId={s.B}", manager), "caja activa de otra sede");
        AssertForeign(await SendAsync(HttpMethod.Get, $"/api/cages?branchId={s.B}", manager), "jaulas de otra sede");
        AssertForeign(await SendAsync(HttpMethod.Get, $"/api/sales?branchId={Nil}", manager), "todas con una sola sede");

        // Escritura: crear en la sede ajena, abrir su caja, cambiar sus preferencias.
        AssertForeign(await SendAsync(HttpMethod.Post, "/api/cages", manager, new { name = "Ajena", size = "MEDIUM", branchId = s.B }),
            "crear jaula en otra sede");
        JsonElement me = await _api.GetAsync("/api/auth/me", manager);
        AssertForeign(await SendAsync(HttpMethod.Post, "/api/cash-sessions", manager,
            new { branchId = s.B, cashierId = me.GetProperty("userId").GetGuid(), openingAmount = 10 }), "abrir caja en otra sede");
        AssertForeign(await SendAsync(HttpMethod.Put, $"/api/branches/{s.B}/preferences/agenda.slotMinutes", manager, new { value = "30" }),
            "preferencias de otra sede");
        Assert.Equal(0L, await _api.ScalarAsync(
            $"SELECT count(*) FROM {ApiFixture.TenantSchema}.cages WHERE name = 'Ajena'") is long n ? n : -1);

        // En su propia sede sí escribe.
        var (own, _) = await SendAsync(HttpMethod.Post, "/api/cages", manager, new { name = "Propia " + Guid.NewGuid().ToString("N")[..6], size = "MEDIUM", branchId = s.A });
        Assert.Equal(HttpStatusCode.Created, own);
    }

    [Fact]
    public async Task Usuario_con_dos_sedes_ve_las_suyas_y_todas_solo_con_permiso_y_solo_sus_datos()
    {
        Setup s = await SetupAsync();
        string inA = await CageAsync(s.Admin, s.A), inB = await CageAsync(s.Admin, s.B), inC = await CageAsync(s.Admin, s.C);

        // Gerente (settings.branch) con A y B.
        string manager = await UserAsync(s.Admin, SystemRoles.Manager, s.A, s.B);
        var (ownB, pageB) = await SendAsync(HttpMethod.Get, $"/api/cages?branchId={s.B}&pageSize=200", manager);
        Assert.Equal(HttpStatusCode.OK, ownB);
        Assert.Contains(inB, Names(pageB));
        Assert.DoesNotContain(inA, Names(pageB));
        AssertForeign(await SendAsync(HttpMethod.Get, $"/api/cages?branchId={s.C}", manager), "gerente pidiendo C");

        var (all, pageAll) = await SendAsync(HttpMethod.Get, $"/api/cages?branchId={Nil}&pageSize=200", manager);
        Assert.Equal(HttpStatusCode.OK, all);
        List<string> names = Names(pageAll);
        Assert.Contains(inA, names);
        Assert.Contains(inB, names);
        Assert.DoesNotContain(inC, names);
        // Sesión sin sucursal (entró con dos y no eligió) = «Todas» de sus sedes.
        var (none, pageNone) = await SendAsync(HttpMethod.Get, "/api/cages?pageSize=200", manager);
        Assert.Equal(HttpStatusCode.OK, none);
        Assert.DoesNotContain(inC, Names(pageNone));

        // Recepcionista (sin el permiso de la vista consolidada) con A y B: su sede sí, «Todas» no.
        string receptionist = await UserAsync(s.Admin, SystemRoles.Receptionist, s.A, s.B);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, $"/api/sales?branchId={s.B}", receptionist)).Status);
        AssertForeign(await SendAsync(HttpMethod.Get, $"/api/sales?branchId={Nil}", receptionist), "todas sin permiso");
        AssertForeign(await SendAsync(HttpMethod.Get, "/api/sales", receptionist), "sesión sin sucursal y sin permiso");
    }

    [Fact]
    public async Task El_administrador_abarca_todas_las_sedes_de_la_clinica()
    {
        Setup s = await SetupAsync();
        string inC = await CageAsync(s.Admin, s.C);
        var (one, pageC) = await SendAsync(HttpMethod.Get, $"/api/cages?branchId={s.C}&pageSize=200", s.Admin);
        Assert.Equal(HttpStatusCode.OK, one);
        Assert.Contains(inC, Names(pageC));
        var (all, pageAll) = await SendAsync(HttpMethod.Get, $"/api/cages?branchId={Nil}&pageSize=200", s.Admin);
        Assert.Equal(HttpStatusCode.OK, all);
        Assert.Contains(inC, Names(pageAll));
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, $"/api/sales?branchId={s.B}", s.Admin)).Status);
    }

    [Fact]
    public async Task Reportes_graphql_rechazan_una_sede_ajena()
    {
        Setup s = await SetupAsync();
        string manager = await UserAsync(s.Admin, SystemRoles.Manager, s.A);
        string query = "query($f: ReportFiltersInput) { reportsDashboard(filters: $f) { generatedAt } }";

        var (ok, okBody) = await SendAsync(HttpMethod.Post, "/api/reports/graphql", manager,
            new { query, variables = new { f = new { branchIds = new[] { s.A.ToString() }, modules = new[] { "SALES" } } } });
        Assert.True(ok == HttpStatusCode.OK && !okBody.TryGetProperty("errors", out _), okBody.ToString());

        var (_, body) = await SendAsync(HttpMethod.Post, "/api/reports/graphql", manager,
            new { query, variables = new { f = new { branchIds = new[] { s.B.ToString() }, modules = new[] { "SALES" } } } });
        Assert.True(body.TryGetProperty("errors", out JsonElement errors), body.ToString());
        Assert.Equal("FORBIDDEN", errors[0].GetProperty("extensions").GetProperty("code").GetString());
    }

    /// <summary>
    /// Recorre TODOS los endpoints que reciben la sucursal por ruta o query: un usuario con todos los permisos (salvo administrar
    /// sucursales) y una sola sede pasa el control con su sede (no 403: el permiso alcanza) y recibe 403 al pedir otra, en cada uno.
    /// El cuerpo del 403 es genérico a propósito, por eso se compara con la misma llamada sobre su sede.
    /// </summary>
    [Fact]
    public async Task Cada_endpoint_con_sucursal_por_parametro_rechaza_una_sede_ajena()
    {
        Setup s = await SetupAsync();
        string token = await UserAsync(s.Admin, await AlmostAllRoleAsync(s.Admin), s.A);

        IEnumerable<Endpoint> endpoints = _api.Services.GetRequiredService<EndpointDataSource>().Endpoints;
        IReadOnlyDictionary<string, IReadOnlyList<string>> carriers = BranchScopeGuard.BranchCarriers(endpoints);
        List<(string Key, RouteEndpoint Endpoint)> byParameter = EndpointCatalog.Enumerate(endpoints)
            .Where(e => carriers.TryGetValue(e.Key, out var f) && f.Any(x => !x.Contains('.')))
            .Where(e => EndpointAccessMap.Rules[e.Key].Kind != AccessKind.Public)
            .ToList();
        Assert.True(byParameter.Count >= 30, $"se esperaban los ~33 endpoints con sucursal por parámetro, llegaron {byParameter.Count}");

        List<string> failures = [];
        foreach ((string key, RouteEndpoint endpoint) in byParameter)
        {
            (HttpMethod method, string ownUrl) = Concrete(key, endpoint, s.A);
            var own = await SendAsync(method, ownUrl, token, method == HttpMethod.Get ? null : new { });
            if (own.Status == HttpStatusCode.Forbidden) failures.Add($"{key} ({ownUrl}) con su sede → 403 {own.Body}");

            (_, string url) = Concrete(key, endpoint, s.B);
            var r = await SendAsync(method, url, token, method == HttpMethod.Get ? null : new { });
            if (r.Status != HttpStatusCode.Forbidden || r.Body.GetProperty("code").GetString() != "FORBIDDEN")
                failures.Add($"{key} ({url}) con sede ajena → {(int)r.Status} {r.Body}");
        }
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    [Fact]
    public void La_verificacion_de_arranque_falla_si_un_endpoint_recibe_sucursal_sin_el_servicio_de_alcance()
    {
        IEnumerable<Endpoint> real = _api.Services.GetRequiredService<EndpointDataSource>().Endpoints;
        BranchScopeGuard.Verify(real);

        var builder = new RouteEndpointBuilder(_ => Task.CompletedTask, RoutePatternFactory.Parse("/api/sin-alcance"), 0);
        builder.Metadata.Add(new HttpMethodMetadata(["GET"]));
        builder.Metadata.Add(typeof(BranchScopeTests).GetMethod(nameof(SinAlcance), BindingFlags.NonPublic | BindingFlags.Static)!);
        var error = Assert.Throws<InvalidOperationException>(() => BranchScopeGuard.Verify(real.Append(builder.Build())));
        Assert.Contains("GET /api/sin-alcance recibe sucursal (branchId) sin pasar por IBranchScope", error.Message);
    }

    private static void SinAlcance(Guid? branchId) { }

    /// <summary>URL concreta: la sucursal en su parámetro, el resto de los obligatorios con un valor cualquiera.</summary>
    private static (HttpMethod, string) Concrete(string key, RouteEndpoint endpoint, Guid branch)
    {
        string[] parts = key.Split(' ', 2);
        string path = TemplateParams().Replace(parts[1], m =>
            m.Value.StartsWith("{branchId", StringComparison.OrdinalIgnoreCase) ? branch.ToString()
            : m.Value.Contains(":guid") ? Guid.NewGuid().ToString() : "x");
        var routeNames = endpoint.RoutePattern.Parameters.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var query = new List<string>();
        foreach (ParameterInfo p in endpoint.Metadata.GetMetadata<MethodInfo>()!.GetParameters())
        {
            if (p.Name is null || routeNames.Contains(p.Name)) continue;
            if (p.Name.Equals("branchId", StringComparison.OrdinalIgnoreCase)) { query.Add($"branchId={branch}"); continue; }
            if (p.HasDefaultValue || Nullable.GetUnderlyingType(p.ParameterType) is not null) continue;
            Type t = p.ParameterType;
            string? value = t == typeof(Guid) ? Guid.NewGuid().ToString()
                : t == typeof(string) ? "x"
                : t == typeof(bool) ? "true"
                : t == typeof(int) ? "0"
                : null;
            if (value is not null) query.Add($"{p.Name}={value}");
        }
        string url = path.TrimEnd('/') + (query.Count > 0 ? "?" + string.Join('&', query) : "");
        return (new HttpMethod(parts[0]), url);
    }

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex TemplateParams();
}
