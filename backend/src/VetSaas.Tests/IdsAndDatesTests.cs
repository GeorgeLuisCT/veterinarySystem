using System.Net;
using System.Text.Json;
using VetSaas.Shared.Infrastructure.Json;

namespace VetSaas.Tests;

/// <summary>
/// ADR 0003 §5 y §8: ids UUID v7 generados por la aplicación, rutas <c>{id:guid}</c> (404 si no existe, 400 <c>BAD_INPUT</c> si no es
/// un UUID) e instantes en <c>timestamptz</c> UTC que se escriben con «Z» y se leen en la zona de la sucursal si llegan sin zona.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class IdsAndDatesTests
{
    private readonly ApiFixture _api;

    public IdsAndDatesTests(ApiFixture api)
    {
        _api = api;
        _api.ResetLimiter();
    }

    private async Task<Guid> NewTreasuryAccountAsync(string admin)
    {
        var (response, body) = await _api.PostAsync("/api/treasury-accounts",
            new { name = "Caja chica " + Guid.NewGuid().ToString("N")[..6], type = "CASH" }, bearer: admin);
        Assert.True(response.StatusCode == HttpStatusCode.OK, body.ToString());
        return body.GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task Los_ids_nuevos_son_UUID_version_7()
    {
        string admin = await _api.LoginAsync();
        Guid id = await NewTreasuryAccountAsync(admin);
        Assert.Equal(7, id.Version);
        Assert.Equal(7, (await _api.FirstBranchIdAsync(admin)).Version);
    }

    [Fact]
    public async Task Un_UUID_que_no_existe_responde_404_NOT_FOUND()
    {
        string admin = await _api.LoginAsync();
        string missing = Guid.CreateVersion7().ToString();
        foreach (string url in new[] { $"/api/treasury-accounts/{missing}", $"/api/customers/get?id={missing}" })
        {
            var (response, body) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Get, url, bearer: admin));
            AuthFlowTests.AssertError(response, body, HttpStatusCode.NotFound, "NOT_FOUND");
        }
    }

    [Theory]
    [InlineData("GET", "/api/treasury-accounts/123", "id")]
    [InlineData("GET", "/api/treasury-accounts/no-es-un-id", "id")]
    [InlineData("PUT", "/api/branches/42", "id")]
    [InlineData("GET", "/api/branches/1/preferences", "branchId")]
    [InlineData("GET", "/api/customers/get?id=17", "id")]
    public async Task Un_id_mal_formado_responde_400_BAD_INPUT_con_el_campo(string method, string url, string field)
    {
        string admin = await _api.LoginAsync();
        var request = ApiFixture.Request(new HttpMethod(method), url, method == "GET" ? null : new { timeZone = "America/Lima" },
            bearer: admin);
        var (response, body) = await _api.SendAsync(request);
        AuthFlowTests.AssertError(response, body, HttpStatusCode.BadRequest, "BAD_INPUT");
        Assert.Equal(field, body.GetProperty("errors")[0].GetProperty("field").GetString());
    }

    [Fact]
    public async Task Una_ruta_inexistente_sigue_respondiendo_404()
    {
        string admin = await _api.LoginAsync();
        var (response, body) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Get, "/api/no-existe/123", bearer: admin));
        AuthFlowTests.AssertError(response, body, HttpStatusCode.NotFound, "NOT_FOUND");
    }

    [Fact]
    public async Task Una_hora_sin_zona_es_de_la_sucursal_se_guarda_en_UTC_y_vuelve_con_Z()
    {
        string admin = await _api.LoginAsync();
        Guid account = await NewTreasuryAccountAsync(admin);

        // Sin zona: 10:30 en Lima (UTC-5) son las 15:30 UTC.
        JsonElement local = await MovementAsync(admin, account, "2026-12-19T10:30:00");
        Assert.Equal("2026-12-19T15:30:00Z", local.GetProperty("movementDate").GetString());
        // Con offset se respeta el instante: 10:30 en UTC-3 son las 13:30 UTC.
        JsonElement offset = await MovementAsync(admin, account, "2026-12-19T10:30:00-03:00");
        Assert.Equal("2026-12-19T13:30:00Z", offset.GetProperty("movementDate").GetString());

        // En la base: timestamptz con el instante UTC (leído en UTC no depende de la zona de la sesión de PostgreSQL).
        object? stored = await _api.ScalarAsync(
            $"SELECT to_char(movement_date AT TIME ZONE 'UTC', 'YYYY-MM-DD HH24:MI') FROM {ApiFixture.TenantSchema}.treasury_account_movements WHERE id = @id",
            ("id", local.GetProperty("id").GetGuid()));
        Assert.Equal("2026-12-19 15:30", stored);
    }

    [Fact]
    public async Task La_hora_sin_zona_se_interpreta_en_la_zona_de_la_sucursal_de_la_sesion()
    {
        string admin = await _api.LoginAsync();
        Guid branchId = await _api.FirstBranchIdAsync(admin);
        Guid account = await NewTreasuryAccountAsync(admin);
        try
        {
            var (changed, _) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/branches/{branchId}",
                new { timeZone = "Europe/Madrid" }, bearer: admin));
            Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
            // 10:00 de julio en Madrid (UTC+2 en verano) son las 08:00 UTC.
            JsonElement movement = await MovementAsync(admin, account, "2026-07-01T10:00:00");
            Assert.Equal("2026-07-01T08:00:00Z", movement.GetProperty("movementDate").GetString());
        }
        finally
        {
            await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/branches/{branchId}", new { timeZone = "America/Lima" },
                bearer: admin));
        }
    }

    [Fact]
    public async Task Ninguna_columna_guarda_hora_sin_zona_ni_ids_numericos()
    {
        await _api.LoginAsync();
        object? withoutZone = await _api.ScalarAsync("""
            SELECT string_agg(table_schema || '.' || table_name || '.' || column_name, ', ')
            FROM information_schema.columns
            WHERE table_schema IN ('platform', @schema) AND data_type = 'timestamp without time zone'
            """, ("schema", ApiFixture.TenantSchema));
        Assert.True(withoutZone is DBNull or null, $"Columnas sin zona: {withoutZone}");

        object? numericIds = await _api.ScalarAsync("""
            SELECT string_agg(table_schema || '.' || table_name || '.' || column_name, ', ')
            FROM information_schema.columns
            WHERE table_schema IN ('platform', @schema) AND data_type IN ('bigint', 'integer', 'smallint')
              AND (column_name = 'id' OR column_name LIKE '%\_id')
            """, ("schema", ApiFixture.TenantSchema));
        Assert.True(numericIds is DBNull or null, $"Ids numéricos: {numericIds}");
    }

    [Fact]
    public void El_formato_de_instante_marca_UTC_con_Z_y_deja_sin_zona_la_hora_de_pared()
    {
        Assert.Equal("2026-12-19T15:30:00Z", Instants.Format(new DateTime(2026, 12, 19, 15, 30, 0, DateTimeKind.Utc)));
        Assert.Equal("2026-12-19T10:30:00", Instants.Format(new DateTime(2026, 12, 19, 10, 30, 0, DateTimeKind.Unspecified)));
        // Sin petición en curso la zona es la por defecto (America/Lima).
        Assert.Equal(new DateTime(2026, 12, 19, 15, 30, 0, DateTimeKind.Utc), Instants.ParseToUtc("2026-12-19T10:30"));
        Assert.Equal(DateTimeKind.Utc, Instants.ParseToUtc("2026-12-19T10:30:00Z")!.Value.Kind);
        Assert.Null(Instants.ParseToUtc("ayer"));
    }

    private async Task<JsonElement> MovementAsync(string admin, Guid account, string movementDate)
    {
        var (response, body) = await _api.PostAsync($"/api/treasury-accounts/{account}/movements",
            new { amount = 10m, description = "Prueba de hora", movementDate, income = true }, bearer: admin);
        Assert.True(response.StatusCode == HttpStatusCode.OK, body.ToString());
        return body;
    }
}
