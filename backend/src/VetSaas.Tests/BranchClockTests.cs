using System.Net;
using Microsoft.Extensions.Configuration;
using VetSaas.Shared.Infrastructure.Time;

namespace VetSaas.Tests;

/// <summary>«Hoy» por zona de la sucursal (ADR 0003 §5), en el límite de medianoche.</summary>
public sealed class BranchClockTests
{
    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class Zones(Dictionary<Guid, string> zones) : IBranchTimeZoneSource
    {
        public string? ZoneIdOf(Guid branchId) => zones.GetValueOrDefault(branchId);
    }

    private static readonly Guid Lima = Guid.CreateVersion7(), Madrid = Guid.CreateVersion7(), Invented = Guid.CreateVersion7();

    private static BranchClock Clock(DateTimeOffset utcNow) => new(new FixedTime(utcNow),
        new Zones(new() { [Lima] = "America/Lima", [Madrid] = "Europe/Madrid", [Invented] = "Zona/Inventada" }),
        new ConfigurationBuilder().Build());

    [Fact]
    public void Un_minuto_antes_de_medianoche_en_Lima_sigue_siendo_el_dia_anterior()
    {
        // 04:59 UTC del 20 = 23:59 del 19 en Lima (UTC-5); en Madrid ya es el 20.
        BranchClock clock = Clock(new DateTimeOffset(2026, 12, 20, 4, 59, 0, TimeSpan.Zero));
        Assert.Equal(new DateOnly(2026, 12, 19), clock.TodayIn(Lima));
        Assert.Equal(new DateTime(2026, 12, 19, 23, 59, 0), clock.NowIn(Lima));
        Assert.Equal(new DateOnly(2026, 12, 20), clock.TodayIn(Madrid));
        // Con «UTC.Date» se habría tomado el 20 para Lima: es justo el error que evita IBranchClock.
        Assert.NotEqual(DateOnly.FromDateTime(clock.UtcNow), clock.TodayIn(Lima));
    }

    [Fact]
    public void A_medianoche_en_punto_cambia_el_dia()
    {
        BranchClock clock = Clock(new DateTimeOffset(2026, 12, 20, 5, 0, 0, TimeSpan.Zero));
        Assert.Equal(new DateOnly(2026, 12, 20), clock.TodayIn(Lima));
        Assert.Equal(new DateTime(2026, 12, 20, 0, 0, 0), clock.NowIn(Lima));
    }

    [Fact]
    public void Cambio_de_mes_y_de_anio_segun_la_sucursal()
    {
        BranchClock clock = Clock(new DateTimeOffset(2027, 1, 1, 3, 0, 0, TimeSpan.Zero));
        Assert.Equal(new DateOnly(2026, 12, 31), clock.TodayIn(Lima));
        Assert.Equal(new DateOnly(2027, 1, 1), clock.TodayIn(Madrid));
    }

    [Fact]
    public void Sin_sucursal_o_con_zona_invalida_usa_America_Lima()
    {
        BranchClock clock = Clock(new DateTimeOffset(2026, 12, 20, 4, 30, 0, TimeSpan.Zero));
        Assert.Equal(new DateOnly(2026, 12, 19), clock.TodayIn(null));
        Assert.Equal(new DateOnly(2026, 12, 19), clock.TodayIn(Invented));
        Assert.Equal(new DateOnly(2026, 12, 19), clock.TodayIn(Guid.CreateVersion7()));
        Assert.Equal(new DateOnly(2026, 12, 19), clock.Today);
    }

    [Fact]
    public void El_inicio_del_dia_local_se_convierte_a_UTC()
    {
        BranchClock clock = Clock(DateTimeOffset.UtcNow);
        Assert.Equal(new DateTime(2026, 12, 19, 5, 0, 0, DateTimeKind.Utc), clock.ToUtc(new DateTime(2026, 12, 19), Lima));
        Assert.Equal(new DateTime(2026, 12, 18, 23, 0, 0, DateTimeKind.Utc), clock.ToUtc(new DateTime(2026, 12, 19), Madrid));
    }
}

/// <summary>Zona por sucursal editable y salud de la API.</summary>
[Collection(ApiCollection.Name)]
public sealed class BranchZoneAndHealthTests
{
    private readonly ApiFixture _api;

    public BranchZoneAndHealthTests(ApiFixture api)
    {
        _api = api;
        _api.ResetLimiter();
    }

    [Fact]
    public async Task La_sucursal_nace_en_America_Lima_y_acepta_solo_zonas_IANA()
    {
        string admin = await _api.LoginAsync();
        Guid branchId = await _api.FirstBranchIdAsync(admin);
        var branches = await _api.GetAsync("/api/branches", admin);
        Assert.Equal("America/Lima", branches[0].GetProperty("timeZone").GetString());

        var (bad, badBody) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/branches/{branchId}",
            new { timeZone = "Lima/Peru" }, bearer: admin));
        AuthFlowTests.AssertError(bad, badBody, HttpStatusCode.BadRequest, "VALIDATION_ERROR");

        var (ok, body) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/branches/{branchId}",
            new { timeZone = "America/Bogota" }, bearer: admin));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal("America/Bogota", body.GetProperty("timeZone").GetString());
        await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/branches/{branchId}", new { timeZone = "America/Lima" }, bearer: admin));
    }

    [Fact]
    public async Task Health_ready_responde_200_con_la_base_arriba()
    {
        foreach (string url in new[] { "/health", "/health/ready", "/api/health/ready" })
        {
            var (response, _) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Get, url, tenant: null));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
