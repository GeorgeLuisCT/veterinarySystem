using System.Net;
using System.Text.Json;
using Npgsql;
using VetSaas.Modules.Audit;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Tests;

/// <summary>Registro de auditoría solo de anexado, en la misma transacción y con su autor (ADR 0003 §7).</summary>
[Collection(ApiCollection.Name)]
public sealed class AuditTests
{
    private readonly ApiFixture _api;

    public AuditTests(ApiFixture api)
    {
        _api = api;
        _api.ResetLimiter();
    }

    private Task<object?> CountAsync(string evt, string? entityId = null) => _api.ScalarAsync(
        $"SELECT count(*) FROM {ApiFixture.TenantSchema}.audit_logs WHERE event = @e AND (@id = '' OR entity_id = @id)",
        ("e", evt), ("id", entityId ?? ""));

    [Fact]
    public async Task Login_correcto_y_fallido_quedan_registrados()
    {
        long before = (long)(await CountAsync(AuditEvents.LoginSucceeded))!;
        long failedBefore = (long)(await CountAsync(AuditEvents.LoginFailed))!;
        await _api.PostAsync("/api/auth/login", new { email = ApiFixture.AdminEmail, password = "equivocada-123" });
        await _api.LoginAsync();
        Assert.Equal(before + 1, (long)(await CountAsync(AuditEvents.LoginSucceeded))!);
        Assert.Equal(failedBefore + 1, (long)(await CountAsync(AuditEvents.LoginFailed))!);
        object? ip = await _api.ScalarAsync(
            $"SELECT actor_email FROM {ApiFixture.TenantSchema}.audit_logs WHERE event = 'auth.login' ORDER BY occurred_at DESC LIMIT 1");
        Assert.Equal(ApiFixture.AdminEmail, ip);
    }

    [Fact]
    public async Task Cliente_creado_y_modificado_guarda_antes_y_despues()
    {
        string admin = await _api.LoginAsync();
        JsonElement types = await _api.GetAsync("/api/document-types", admin);
        Guid typeId = types[0].GetProperty("id").GetGuid();
        string doc = Random.Shared.NextInt64(10_000_000, 99_999_999).ToString();
        var (created, customer) = await _api.PostAsync("/api/customers/create",
            new { name = "Ana Auditada", documentTypeId = typeId, documentNumber = doc }, bearer: admin);
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        string id = customer.GetProperty("id").GetGuid().ToString();
        Assert.Equal(1L, await CountAsync(AuditEvents.CustomerCreated, id));

        var (updated, _) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, "/api/customers/update",
            new { id = Guid.Parse(id), name = "Ana Auditada Ríos", documentTypeId = typeId, documentNumber = doc }, bearer: admin));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        JsonElement page = await _api.GetAsync($"/api/audit-logs?entityType=customer&entityId={id}", admin);
        JsonElement last = page.GetProperty("content")[0];
        Assert.Equal(AuditEvents.CustomerUpdated, last.GetProperty("event").GetString());
        Assert.Equal("Ana Auditada", last.GetProperty("before").GetProperty("name").GetString());
        Assert.Equal("Ana Auditada Ríos", last.GetProperty("after").GetProperty("name").GetString());
        Assert.Equal(ApiFixture.AdminEmail, last.GetProperty("actorEmail").GetString());
        Assert.NotEqual(Guid.Empty, last.GetProperty("actorUserId").GetGuid());
    }

    [Fact]
    public async Task La_tabla_rechaza_update_delete_y_truncate()
    {
        await _api.LoginAsync(); // asegura al menos una fila (un UPDATE sin filas no dispara el trigger por fila)
        await _api.ExecuteAsync("""
            INSERT INTO platform.platform_audit_logs (id, actor_email, action, target_type, summary, created_at)
            VALUES (gen_random_uuid(), 'prueba@vet.test', 'test.row', 'test', 'fila de prueba', now())
            """);
        foreach (string sql in new[]
                 {
                     $"UPDATE {ApiFixture.TenantSchema}.audit_logs SET summary = 'x'",
                     $"DELETE FROM {ApiFixture.TenantSchema}.audit_logs",
                     $"TRUNCATE {ApiFixture.TenantSchema}.audit_logs",
                     "UPDATE platform.platform_audit_logs SET action = 'x'",
                 })
        {
            var error = await Assert.ThrowsAsync<PostgresException>(() => _api.ExecuteAsync(sql));
            Assert.Equal("42501", error.SqlState);
        }
    }

    [Fact]
    public async Task Cambio_de_roles_y_consulta_con_permiso_propio()
    {
        string admin = await _api.LoginAsync();
        string email = await _api.CreateUserAsync(admin, SystemRoles.Receptionist);
        string reception = await _api.LoginAsync(email, TestSupport.UserPassword);
        var (denied, deniedBody) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Get, "/api/audit-logs", bearer: reception));
        AuthFlowTests.AssertError(denied, deniedBody, HttpStatusCode.Forbidden, "FORBIDDEN");

        JsonElement users = await _api.GetAsync($"/api/user/list?active=true&q={email}", admin);
        Guid userId = users.GetProperty("content")[0].GetProperty("userId").GetGuid();
        var (changed, _) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/user/{userId}/roles",
            new { roles = new[] { SystemRoles.Receptionist, SystemRoles.Cashier } }, bearer: admin));
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);

        JsonElement page = await _api.GetAsync($"/api/audit-logs?event={AuditEvents.UserRolesChanged}&entityId={userId}", admin);
        JsonElement row = page.GetProperty("content")[0];
        Assert.Equal(new[] { SystemRoles.Receptionist }, row.GetProperty("before").GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
        Assert.Equal(2, row.GetProperty("after").GetProperty("roles").GetArrayLength());

        JsonElement catalog = await _api.GetAsync("/api/audit-logs/catalog", admin);
        Assert.Equal(AuditEvents.All.Count, catalog.GetProperty("events").GetArrayLength());
    }

    [Fact]
    public void Todo_evento_del_catalogo_tiene_categoria_conocida_y_codigo_unico()
    {
        Assert.Equal(AuditEvents.All.Count, AuditEvents.All.Select(e => e.Code).Distinct().Count());
        Assert.All(AuditEvents.All, e => Assert.Contains(e.Category, AuditEvents.CategoryLabels.Keys));
    }
}
