using System.Net;
using System.Text.Json;

namespace VetSaas.Tests;

/// <summary>
/// ADR 0003 §5: una cita pedida desde el portal público (sin sesión) trae la hora de pared de la <b>sede elegida</b>; se interpreta en
/// la zona de esa sede y no en la zona por defecto (Lima).
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class PublicPortalTimeZoneTests
{
    private readonly ApiFixture _api;

    public PublicPortalTimeZoneTests(ApiFixture api)
    {
        _api = api;
        _api.ResetLimiter();
    }

    private async Task<(Guid DocumentTypeId, string Document, Guid AnimalId)> NewPetAsync(string admin)
    {
        JsonElement types = await _api.GetAsync("/api/document-types", admin);
        Guid typeId = types[0].GetProperty("id").GetGuid();
        string doc = Random.Shared.NextInt64(10_000_000, 99_999_999).ToString();
        var (c, customer) = await _api.PostAsync("/api/customers/create",
            new { name = "Dueña del portal", documentTypeId = typeId, documentNumber = doc }, bearer: admin);
        Assert.True(c.StatusCode == HttpStatusCode.OK, customer.ToString());
        JsonElement catalog = await _api.GetAsync("/api/catalogs/animal_species", admin);
        string species = catalog[0].GetProperty("code").GetString()!;
        var (a, animal) = await _api.PostAsync("/api/animals/create",
            new { name = "Portalito", ownerId = customer.GetProperty("id").GetGuid(), species, birthDate = "2022-03-01" }, bearer: admin);
        Assert.True(a.StatusCode == HttpStatusCode.OK, animal.ToString());
        return (typeId, doc, animal.GetProperty("id").GetGuid());
    }

    private async Task<JsonElement> RequestAppointmentAsync(Guid typeId, string doc, Guid animalId, Guid branchId, string when)
    {
        var (response, body) = await _api.PostAsync("/api/public/appointments/request", new
        {
            documentTypeId = typeId, documentNumber = doc, animalId, branchId, type = "CLINIC",
            preferredDateTime = when, requesterName = "Dueña", requesterEmail = "duena@example.com",
        });
        Assert.True(response.StatusCode == HttpStatusCode.Created, body.ToString());
        return body;
    }

    [Fact]
    public async Task La_cita_del_portal_se_interpreta_en_la_zona_de_la_sede_elegida()
    {
        string admin = await _api.LoginAsync();
        Guid branchId = await _api.FirstBranchIdAsync(admin);
        var (typeId, doc, animalId) = await NewPetAsync(admin);
        // 1 de julio del año próximo: siempre futuro, y verano en Madrid (UTC+2) mientras Lima es UTC-5.
        string when = $"{DateTime.UtcNow.Year + 1}-07-01T10:00:00";
        string year = (DateTime.UtcNow.Year + 1).ToString();
        try
        {
            var (changed, _) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/branches/{branchId}",
                new { timeZone = "Europe/Madrid" }, bearer: admin));
            Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
            JsonElement madrid = await RequestAppointmentAsync(typeId, doc, animalId, branchId, when);
            Assert.Equal($"{year}-07-01T08:00:00Z", madrid.GetProperty("requestedStart").GetString());

            var (back, _) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/branches/{branchId}",
                new { timeZone = "America/Lima" }, bearer: admin));
            Assert.Equal(HttpStatusCode.OK, back.StatusCode);
            JsonElement lima = await RequestAppointmentAsync(typeId, doc, animalId, branchId, when);
            Assert.Equal($"{year}-07-01T15:00:00Z", lima.GetProperty("requestedStart").GetString());

            // Con zona explícita se respeta el instante, sea cual sea la sede.
            JsonElement explicitOffset = await RequestAppointmentAsync(typeId, doc, animalId, branchId, $"{year}-07-01T10:00:00-03:00");
            Assert.Equal($"{year}-07-01T13:00:00Z", explicitOffset.GetProperty("requestedStart").GetString());
        }
        finally
        {
            await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/branches/{branchId}", new { timeZone = "America/Lima" },
                bearer: admin));
        }
    }

    [Fact]
    public async Task Una_hora_pasada_en_la_zona_de_la_sede_se_rechaza_aunque_en_Lima_sea_futura()
    {
        string admin = await _api.LoginAsync();
        Guid branchId = await _api.FirstBranchIdAsync(admin);
        var (typeId, doc, animalId) = await NewPetAsync(admin);
        // Madrid va 6 h por delante de Lima en invierno: la hora de pared de Madrid de hace 3 h aún sería futura si se leyera como Lima.
        string pastInMadrid = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow.AddHours(-3), TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"))
            .ToString("yyyy-MM-dd'T'HH:mm:ss");
        try
        {
            await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/branches/{branchId}", new { timeZone = "Europe/Madrid" }, bearer: admin));
            var (response, body) = await _api.PostAsync("/api/public/appointments/request", new
            {
                documentTypeId = typeId, documentNumber = doc, animalId, branchId, type = "CLINIC",
                preferredDateTime = pastInMadrid, requesterName = "Dueña",
            });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("actual o posterior", body.ToString());
        }
        finally
        {
            await _api.SendAsync(ApiFixture.Request(HttpMethod.Put, $"/api/branches/{branchId}", new { timeZone = "America/Lima" },
                bearer: admin));
        }
    }
}
