using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Tests;

/// <summary>
/// API real sobre PostgreSQL real (ADR 0003 §10: prohibido InMemory/SQLite). Por omisión levanta un contenedor con
/// Testcontainers; con <c>VET_TEST_DB</c> (cadena de conexión a un servidor existente) crea ahí una base temporal.
/// Al arrancar, la API migra la plataforma, crea el superadmin y la clínica <c>clinica-a</c>.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    public const string Tenant = "clinica-a";
    public const string AdminEmail = "admin@clinica-a.pe";
    public const string AdminPassword = "clave-segura-123";
    public const string SuperEmail = "super@vet.test";
    public const string SuperPassword = "superadmin-clave-123";
    public const string TenantSchema = "t_clinica_a";

    private PostgreSqlContainer? _container;
    private string? _serverConnection;
    private string _database = "";
    private WebApplicationFactory<Program>? _factory;

    public string ConnectionString { get; private set; } = "";
    public HttpClient Client { get; private set; } = null!;
    public IServiceProvider Services => _factory!.Services;

    public async Task InitializeAsync()
    {
        string? external = Environment.GetEnvironmentVariable("VET_TEST_DB");
        if (!string.IsNullOrWhiteSpace(external))
        {
            _serverConnection = external;
            _database = "vet_test_" + Guid.NewGuid().ToString("N")[..10];
            await using var admin = new NpgsqlConnection(external);
            await admin.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE {_database}", admin);
            await create.ExecuteNonQueryAsync();
            ConnectionString = new NpgsqlConnectionStringBuilder(external) { Database = _database }.ConnectionString;
        }
        else
        {
            _container = new PostgreSqlBuilder().WithImage("postgres:16-alpine").WithDatabase("vet_test").Build();
            await _container.StartAsync();
            ConnectionString = _container.GetConnectionString();
        }

        var settings = new Dictionary<string, string>
        {
            ["ConnectionStrings__Default"] = ConnectionString,
            ["Jwt__Secret"] = "pruebas-integracion-clave-de-firma-suficientemente-larga-0123456789",
            ["Platform__BootstrapAdminEmail"] = SuperEmail,
            ["Platform__BootstrapAdminPassword"] = SuperPassword,
            ["Tenancy__BootstrapTenant__Slug"] = Tenant,
            ["Tenancy__BootstrapTenant__Name"] = "Clínica A",
            ["Tenancy__BootstrapTenant__AdminEmail"] = "  Admin@Clinica-A.pe ",
            ["Tenancy__BootstrapTenant__AdminPassword"] = AdminPassword,
            ["Billing__JobEnabled"] = "false",
            ["Email__Provider"] = "Console",
            ["Email__DispatcherEnabled"] = "false",
            ["App__BaseUrl"] = "https://vet-app.test",
            ["App__AdminBaseUrl"] = "https://vet-admin.test",
        };
        foreach ((string key, string value) in settings) Environment.SetEnvironmentVariable(key, value);

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Testing"));
        Client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (_factory is not null) await _factory.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        if (_container is not null) await _container.DisposeAsync();
        if (_serverConnection is not null)
        {
            await using var admin = new NpgsqlConnection(_serverConnection);
            await admin.OpenAsync();
            await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS {_database} WITH (FORCE)", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }

    /// <summary>Borra los contadores del límite de intentos (cada prueba empieza limpia).</summary>
    public void ResetLimiter() => Services.GetRequiredService<AttemptLimiter>().Clear();

    public async Task<object?> ScalarAsync(string sql, params (string Name, object Value)[] args)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach ((string name, object value) in args) command.Parameters.AddWithValue(name, value);
        return await command.ExecuteScalarAsync();
    }

    public Task ExecuteAsync(string sql, params (string Name, object Value)[] args) => ScalarAsync(sql, args);

    public static HttpRequestMessage Request(HttpMethod method, string url, object? body = null, string? tenant = Tenant,
        string? bearer = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (tenant is not null) request.Headers.Add("X-Tenant", tenant);
        if (bearer is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        return request;
    }

    public async Task<(HttpResponseMessage Response, JsonElement Body)> SendAsync(HttpRequestMessage request)
    {
        HttpResponseMessage response = await Client.SendAsync(request);
        string text = await response.Content.ReadAsStringAsync();
        JsonElement body = string.IsNullOrWhiteSpace(text) ? default : JsonDocument.Parse(text).RootElement.Clone();
        return (response, body);
    }

    public Task<(HttpResponseMessage Response, JsonElement Body)> PostAsync(string url, object body, string? tenant = Tenant,
        string? bearer = null) => SendAsync(Request(HttpMethod.Post, url, body, tenant, bearer));
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}
