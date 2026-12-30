using System.Net;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Tests;

/// <summary>Esquema de contraseñas del ADR 0003 §1: BCrypt 12 sobre base64(SHA-256), prefijo $bcrypt-sha256$.</summary>
public sealed class PasswordHasherTests
{
    private readonly BcryptPasswordHasher _hasher = new();

    [Fact]
    public void Hash_lleva_el_prefijo_y_factor_12()
    {
        string hash = _hasher.Hash("clave-segura-123");
        Assert.StartsWith("$bcrypt-sha256$$2", hash);
        Assert.Contains("$12$", hash);
        Assert.True(_hasher.Verify("clave-segura-123", hash));
        Assert.False(_hasher.Verify("clave-segura-124", hash));
        Assert.False(_hasher.NeedsRehash(hash));
    }

    [Fact]
    public void Mas_de_72_bytes_cuenta_hasta_el_final()
    {
        // BCrypt directo ignora lo que pasa de 72 bytes; con el SHA-256 previo el final sí cuenta.
        string prefix = new('a', 100);
        string hash = _hasher.Hash(prefix + "final-uno");
        Assert.True(_hasher.Verify(prefix + "final-uno", hash));
        Assert.False(_hasher.Verify(prefix + "final-dos", hash));

        string multibyte = new string('ñ', 120) + "x";
        Assert.False(_hasher.Verify(new string('ñ', 120) + "y", _hasher.Hash(multibyte)));
    }

    [Fact]
    public void Hash_heredado_sin_prefijo_se_acepta_y_pide_rehash()
    {
        string legacy = BCrypt.Net.BCrypt.HashPassword("clave-vieja-123", 10);
        Assert.True(_hasher.Verify("clave-vieja-123", legacy));
        Assert.False(_hasher.Verify("otra", legacy));
        Assert.True(_hasher.NeedsRehash(legacy));
    }

    [Fact]
    public void Hash_desconocido_o_vacio_no_verifica()
    {
        Assert.False(_hasher.Verify("x", ""));
        Assert.False(_hasher.Verify("x", "texto-plano"));
        Assert.False(_hasher.Verify("x", "$bcrypt-sha256$basura"));
    }
}

/// <summary>Al iniciar sesión, un hash heredado se vuelve a guardar con el esquema vigente.</summary>
[Collection(ApiCollection.Name)]
public sealed class PasswordRehashTests
{
    private readonly ApiFixture _api;

    public PasswordRehashTests(ApiFixture api)
    {
        _api = api;
        _api.ResetLimiter();
    }

    [Fact]
    public async Task Login_con_hash_heredado_lo_rehace_con_el_esquema_nuevo()
    {
        string table = $"{ApiFixture.TenantSchema}.users";
        object? original = await _api.ScalarAsync($"SELECT password FROM {table} WHERE email = @e", ("e", ApiFixture.AdminEmail));
        string legacy = BCrypt.Net.BCrypt.HashPassword(ApiFixture.AdminPassword, 10);
        await _api.ExecuteAsync($"UPDATE {table} SET password = @p WHERE email = @e", ("p", legacy), ("e", ApiFixture.AdminEmail));
        try
        {
            var (response, _) = await _api.PostAsync("/api/auth/login",
                new { email = ApiFixture.AdminEmail, password = ApiFixture.AdminPassword });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            string stored = (string)(await _api.ScalarAsync($"SELECT password FROM {table} WHERE email = @e", ("e", ApiFixture.AdminEmail)))!;
            Assert.StartsWith(BcryptPasswordHasher.Prefix, stored);
            Assert.True(new BcryptPasswordHasher().Verify(ApiFixture.AdminPassword, stored));

            var (again, _) = await _api.PostAsync("/api/auth/login",
                new { email = ApiFixture.AdminEmail, password = ApiFixture.AdminPassword });
            Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        }
        finally
        {
            await _api.ExecuteAsync($"UPDATE {table} SET password = @p WHERE email = @e", ("p", (string)original!), ("e", ApiFixture.AdminEmail));
        }
    }

    [Fact]
    public async Task Superadmin_con_hash_heredado_lo_rehace_aunque_falte_el_codigo()
    {
        object? original = await _api.ScalarAsync("SELECT password_hash FROM platform.platform_admins WHERE email = @e", ("e", ApiFixture.SuperEmail));
        Assert.NotNull(original);
        string legacy = BCrypt.Net.BCrypt.HashPassword("super-heredada-123", 10);
        await _api.ExecuteAsync("UPDATE platform.platform_admins SET password_hash = @p WHERE email = @e", ("p", legacy), ("e", ApiFixture.SuperEmail));
        try
        {
            await _api.PostAsync("/api/platform/auth/login", new { email = ApiFixture.SuperEmail, password = "super-heredada-123" }, tenant: null);
            string stored = (string)(await _api.ScalarAsync("SELECT password_hash FROM platform.platform_admins WHERE email = @e", ("e", ApiFixture.SuperEmail)))!;
            Assert.StartsWith(BcryptPasswordHasher.Prefix, stored);
        }
        finally
        {
            await _api.ExecuteAsync("UPDATE platform.platform_admins SET password_hash = @p WHERE email = @e", ("p", (string)original!), ("e", ApiFixture.SuperEmail));
        }
    }
}
