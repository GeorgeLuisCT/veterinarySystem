using System.Net;
using System.Text.Json;

namespace VetSaas.Tests;

/// <summary>Atajos para las pruebas: iniciar sesión y crear usuarios con roles concretos.</summary>
public static class TestSupport
{
    public static async Task<string> LoginAsync(this ApiFixture api, string email = ApiFixture.AdminEmail,
        string password = ApiFixture.AdminPassword)
    {
        var (response, body) = await api.PostAsync("/api/auth/login", new { email, password });
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"login {email}: {(int)response.StatusCode} {body}");
        return body.GetProperty("accessToken").GetString()!;
    }

    public static async Task<JsonElement> GetAsync(this ApiFixture api, string url, string bearer, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var (response, body) = await api.SendAsync(ApiFixture.Request(HttpMethod.Get, url, bearer: bearer));
        Assert.True(response.StatusCode == expected, $"GET {url}: {(int)response.StatusCode} {body}");
        return body;
    }

    public static async Task<long> FirstBranchIdAsync(this ApiFixture api, string adminToken)
    {
        JsonElement branches = await api.GetAsync("/api/branches", adminToken);
        return branches[0].GetProperty("id").GetInt64();
    }

    /// <summary>Crea empleado + usuario con los roles dados (por código) y devuelve su correo; la contraseña es <see cref="UserPassword"/>.</summary>
    public static async Task<string> CreateUserAsync(this ApiFixture api, string adminToken, params string[] roles)
    {
        long branchId = await api.FirstBranchIdAsync(adminToken);
        string suffix = Guid.NewGuid().ToString("N")[..8];
        string email = $"u{suffix}@clinica-a.pe";
        var (employeeResponse, employee) = await api.PostAsync("/api/employees/create", new
        {
            firstName = "Prueba", lastName = suffix, email = $"emp{suffix}@clinica-a.pe", phoneNumber = "999000111", burden = "Pruebas",
            branchIds = new[] { branchId },
        }, bearer: adminToken);
        Assert.True(employeeResponse.StatusCode == HttpStatusCode.OK, $"crear empleado: {employee}");
        var (userResponse, user) = await api.PostAsync("/api/admin/register", new
        {
            email, password = UserPassword, roles, employeeId = employee.GetProperty("id").GetInt64(),
        }, bearer: adminToken);
        Assert.True(userResponse.StatusCode == HttpStatusCode.OK, $"crear usuario: {user}");
        return email;
    }

    public const string UserPassword = "clave-de-prueba-1";
}
