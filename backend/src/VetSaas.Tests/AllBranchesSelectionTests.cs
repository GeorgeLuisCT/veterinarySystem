using VetSaas.Shared.Infrastructure.Security;
using System.Net;
using System.Text.Json;

namespace VetSaas.Tests;

/// <summary>
/// «Todas las sucursales» (POST /api/auth/select-branch con el UUID nulo): solo para quien tiene más de una sucursal activa y el permiso
/// de la vista consolidada (regla de IBranchScope). La sesión queda sin sucursal y /api/auth/me la nombra «Todas las sucursales».
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class AllBranchesSelectionTests
{
    private readonly ApiFixture _api;

    public AllBranchesSelectionTests(ApiFixture api)
    {
        _api = api;
        _api.ResetLimiter();
    }

    private Task<string> NewUserAsync(string admin, params Guid[] branchIds) => NewUserAsync(admin, SystemRoles.Manager, branchIds);

    private async Task<string> NewUserAsync(string admin, string role, params Guid[] branchIds)
    {
        string suffix = Guid.NewGuid().ToString("N")[..8];
        string email = $"m{suffix}@clinica-a.pe";
        var (er, employee) = await _api.PostAsync("/api/employees/create", new
        {
            firstName = "Multi", lastName = suffix, email = $"emp{suffix}@clinica-a.pe", phoneNumber = "999000222", burden = "Pruebas", branchIds,
        }, bearer: admin);
        Assert.True(er.StatusCode == HttpStatusCode.OK, employee.ToString());
        var (ur, user) = await _api.PostAsync("/api/admin/register", new
        {
            email, password = TestSupport.UserPassword, roles = new[] { role },
            employeeId = employee.GetProperty("id").GetGuid(),
        }, bearer: admin);
        Assert.True(ur.StatusCode == HttpStatusCode.OK, user.ToString());
        return email;
    }

    private async Task<Guid> NewBranchAsync(string admin) => (await _api.BranchesAsync(admin, 2))[1];

    [Fact]
    public async Task Con_una_sola_sucursal_la_vista_de_todas_responde_403()
    {
        string admin = await _api.LoginAsync();
        Guid first = await _api.FirstBranchIdAsync(admin);
        string email = await NewUserAsync(admin, first);

        var (login, session) = await _api.PostAsync("/api/auth/login", new { email, password = TestSupport.UserPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var (response, body) = await _api.PostAsync("/api/auth/select-branch",
            new { branchId = Guid.Empty, refreshToken = session.GetProperty("refreshToken").GetString() },
            bearer: session.GetProperty("accessToken").GetString());
        AuthFlowTests.AssertError(response, body, HttpStatusCode.Forbidden, "FORBIDDEN");
    }

    [Fact]
    public async Task Con_varias_sucursales_pero_sin_permiso_de_la_vista_consolidada_responde_403()
    {
        string admin = await _api.LoginAsync();
        Guid first = await _api.FirstBranchIdAsync(admin);
        Guid second = await NewBranchAsync(admin);
        string email = await NewUserAsync(admin, SystemRoles.Receptionist, first, second);

        var (login, session) = await _api.PostAsync("/api/auth/login", new { email, password = TestSupport.UserPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var (response, body) = await _api.PostAsync("/api/auth/select-branch",
            new { branchId = Guid.Empty, refreshToken = session.GetProperty("refreshToken").GetString() },
            bearer: session.GetProperty("accessToken").GetString());
        AuthFlowTests.AssertError(response, body, HttpStatusCode.Forbidden, "FORBIDDEN");
    }

    [Fact]
    public async Task Con_varias_sucursales_se_puede_pasar_a_todas_y_volver_a_una()
    {
        string admin = await _api.LoginAsync();
        Guid first = await _api.FirstBranchIdAsync(admin);
        Guid second = await NewBranchAsync(admin);
        string email = await NewUserAsync(admin, first, second);

        var (login, session) = await _api.PostAsync("/api/auth/login", new { email, password = TestSupport.UserPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(2, session.GetProperty("branches").GetArrayLength());

        var (r1, one) = await _api.PostAsync("/api/auth/select-branch",
            new { branchId = first, refreshToken = session.GetProperty("refreshToken").GetString() },
            bearer: session.GetProperty("accessToken").GetString());
        Assert.True(r1.StatusCode == HttpStatusCode.OK, one.ToString());

        var (r2, all) = await _api.PostAsync("/api/auth/select-branch",
            new { branchId = Guid.Empty, refreshToken = one.GetProperty("refreshToken").GetString() },
            bearer: one.GetProperty("accessToken").GetString());
        Assert.True(r2.StatusCode == HttpStatusCode.OK, all.ToString());

        JsonElement me = await _api.GetAsync("/api/auth/me", all.GetProperty("accessToken").GetString()!);
        Assert.Equal("Todas las sucursales", me.GetProperty("selectedBranch").GetProperty("name").GetString());
        Assert.Equal(Guid.Empty, me.GetProperty("selectedBranch").GetProperty("id").GetGuid());

        var (r3, back) = await _api.PostAsync("/api/auth/select-branch",
            new { branchId = second, refreshToken = all.GetProperty("refreshToken").GetString() },
            bearer: all.GetProperty("accessToken").GetString());
        Assert.True(r3.StatusCode == HttpStatusCode.OK, back.ToString());
        JsonElement me2 = await _api.GetAsync("/api/auth/me", back.GetProperty("accessToken").GetString()!);
        Assert.Equal(second, me2.GetProperty("selectedBranch").GetProperty("id").GetGuid());
    }
}
