using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using VetSaas.Modules.Platform.Application;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Tests;

/// <summary>Flujo completo de autenticación de la app de clínicas (ADR 0003 §1) y formato de error (§4).</summary>
[Collection(ApiCollection.Name)]
public sealed class AuthFlowTests
{
    private readonly ApiFixture _api;

    public AuthFlowTests(ApiFixture api)
    {
        _api = api;
        _api.ResetLimiter();
    }

    internal static void AssertError(HttpResponseMessage response, JsonElement body, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("message").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("traceId").GetString()));
        Assert.True(body.TryGetProperty("errors", out _), "el cuerpo de error siempre trae «errors» (puede ser null)");
    }

    private async Task<JsonElement> LoginAsync(string email = ApiFixture.AdminEmail, string password = ApiFixture.AdminPassword)
    {
        var (response, body) = await _api.PostAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return body;
    }

    [Fact]
    public async Task Login_con_correo_normalizado_emite_access_y_refresh()
    {
        JsonElement session = await LoginAsync("  ADMIN@Clinica-A.PE ");
        string access = session.GetProperty("accessToken").GetString()!;
        Assert.False(string.IsNullOrEmpty(session.GetProperty("refreshToken").GetString()));
        Assert.Equal(900, session.GetProperty("expiresIn").GetInt32());

        var (me, body) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Get, "/api/auth/me", bearer: access));
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(ApiFixture.AdminEmail, body.GetProperty("loginEmail").GetString());

        // El correo quedó guardado normalizado (la semilla lo recibió con espacios y mayúsculas).
        object? stored = await _api.ScalarAsync($"SELECT email FROM {ApiFixture.TenantSchema}.users ORDER BY id LIMIT 1");
        Assert.Equal(ApiFixture.AdminEmail, stored);
    }

    [Fact]
    public async Task Login_fallido_responde_siempre_lo_mismo()
    {
        var wrongPassword = await _api.PostAsync("/api/auth/login", new { email = ApiFixture.AdminEmail, password = "otra-clave-999" });
        var unknownEmail = await _api.PostAsync("/api/auth/login", new { email = "nadie@clinica-a.pe", password = "otra-clave-999" });
        var unknownTenant = await _api.PostAsync("/api/auth/login",
            new { email = ApiFixture.AdminEmail, password = ApiFixture.AdminPassword }, tenant: "no-existe");
        var noTenant = await _api.PostAsync("/api/auth/login",
            new { email = ApiFixture.AdminEmail, password = ApiFixture.AdminPassword }, tenant: null);

        foreach (var (response, body) in new[] { wrongPassword, unknownEmail, unknownTenant, noTenant })
        {
            AssertError(response, body, HttpStatusCode.Unauthorized, "INVALID_CREDENTIALS");
            Assert.Equal(wrongPassword.Body.GetProperty("message").GetString(), body.GetProperty("message").GetString());
        }
    }

    [Fact]
    public async Task Usuario_desactivado_se_informa_solo_con_la_contrasena_correcta()
    {
        await _api.ExecuteAsync($"UPDATE {ApiFixture.TenantSchema}.users SET is_active = false WHERE email = @e",
            ("e", ApiFixture.AdminEmail));
        try
        {
            var wrong = await _api.PostAsync("/api/auth/login", new { email = ApiFixture.AdminEmail, password = "otra-clave-999" });
            AssertError(wrong.Response, wrong.Body, HttpStatusCode.Unauthorized, "INVALID_CREDENTIALS");
            var right = await _api.PostAsync("/api/auth/login", new { email = ApiFixture.AdminEmail, password = ApiFixture.AdminPassword });
            AssertError(right.Response, right.Body, HttpStatusCode.Forbidden, "USER_DISABLED");
        }
        finally
        {
            await _api.ExecuteAsync($"UPDATE {ApiFixture.TenantSchema}.users SET is_active = true WHERE email = @e",
                ("e", ApiFixture.AdminEmail));
        }
    }

    [Fact]
    public async Task Refresh_rota_y_el_reuso_revoca_toda_la_familia()
    {
        JsonElement session = await LoginAsync();
        string first = session.GetProperty("refreshToken").GetString()!;

        var (ok, rotated) = await _api.PostAsync("/api/auth/refresh", new { refreshToken = first });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        string second = rotated.GetProperty("refreshToken").GetString()!;
        Assert.NotEqual(first, second);
        Assert.False(string.IsNullOrEmpty(rotated.GetProperty("accessToken").GetString()));

        // Reuso del primero: 401 y se revoca la familia, así que el segundo (legítimo) tampoco sirve.
        var reuse = await _api.PostAsync("/api/auth/refresh", new { refreshToken = first });
        AssertError(reuse.Response, reuse.Body, HttpStatusCode.Unauthorized, "TOKEN_INVALID");
        var afterReuse = await _api.PostAsync("/api/auth/refresh", new { refreshToken = second });
        AssertError(afterReuse.Response, afterReuse.Body, HttpStatusCode.Unauthorized, "TOKEN_INVALID");

        // En la base solo hay hashes, nunca el token.
        object? count = await _api.ScalarAsync(
            $"SELECT count(*) FROM {ApiFixture.TenantSchema}.refresh_tokens WHERE token_hash = @raw", ("raw", first));
        Assert.Equal(0L, count);
    }

    [Fact]
    public async Task Logout_revoca_el_refresh()
    {
        JsonElement session = await LoginAsync();
        string refresh = session.GetProperty("refreshToken").GetString()!;
        var (logout, _) = await _api.PostAsync("/api/auth/logout", new { refreshToken = refresh });
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
        var again = await _api.PostAsync("/api/auth/refresh", new { refreshToken = refresh });
        AssertError(again.Response, again.Body, HttpStatusCode.Unauthorized, "TOKEN_INVALID");
    }

    [Fact]
    public async Task Forgot_password_responde_200_igual_exista_o_no_el_correo()
    {
        var known = await _api.PostAsync("/api/auth/forgot-password", new { email = ApiFixture.AdminEmail });
        var unknown = await _api.PostAsync("/api/auth/forgot-password", new { email = "nadie@clinica-a.pe" });
        var noTenant = await _api.PostAsync("/api/auth/forgot-password", new { email = ApiFixture.AdminEmail }, tenant: "no-existe");
        foreach (var (response, body) in new[] { known, unknown, noTenant })
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(known.Body.GetProperty("message").GetString(), body.GetProperty("message").GetString());
        }
    }

    [Fact]
    public async Task Reset_password_valido_cambia_la_clave_revoca_sesiones_y_es_de_un_solo_uso()
    {
        JsonElement session = await LoginAsync();
        string oldRefresh = session.GetProperty("refreshToken").GetString()!;

        string token = await RequestResetTokenAsync();
        const string newPassword = "nueva-clave-456";
        var (reset, _) = await _api.PostAsync("/api/auth/reset-password", new { token, newPassword });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        var reused = await _api.PostAsync("/api/auth/reset-password", new { token, newPassword = "otra-clave-789" });
        AssertError(reused.Response, reused.Body, HttpStatusCode.Unauthorized, "TOKEN_INVALID");

        var oldSession = await _api.PostAsync("/api/auth/refresh", new { refreshToken = oldRefresh });
        AssertError(oldSession.Response, oldSession.Body, HttpStatusCode.Unauthorized, "TOKEN_INVALID");

        var oldPassword = await _api.PostAsync("/api/auth/login", new { email = ApiFixture.AdminEmail, password = ApiFixture.AdminPassword });
        AssertError(oldPassword.Response, oldPassword.Body, HttpStatusCode.Unauthorized, "INVALID_CREDENTIALS");
        await LoginAsync(password: newPassword);

        // Se deja la clave original para las demás pruebas.
        string back = await RequestResetTokenAsync();
        var (restore, _) = await _api.PostAsync("/api/auth/reset-password", new { token = back, newPassword = ApiFixture.AdminPassword });
        Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
    }

    [Fact]
    public async Task Reset_password_con_token_vencido_o_reemplazado_falla()
    {
        string first = await RequestResetTokenAsync();
        string second = await RequestResetTokenAsync();
        // Pedir uno nuevo invalida el anterior.
        var replaced = await _api.PostAsync("/api/auth/reset-password", new { token = first, newPassword = "nueva-clave-456" });
        AssertError(replaced.Response, replaced.Body, HttpStatusCode.Unauthorized, "TOKEN_INVALID");

        await _api.ExecuteAsync($"UPDATE {ApiFixture.TenantSchema}.password_reset_tokens SET expires_at = now() - interval '1 minute' WHERE token_hash = @h",
            ("h", OpaqueToken.Hash(second)));
        var expired = await _api.PostAsync("/api/auth/reset-password", new { token = second, newPassword = "nueva-clave-456" });
        AssertError(expired.Response, expired.Body, HttpStatusCode.Unauthorized, "TOKEN_INVALID");

        var garbage = await _api.PostAsync("/api/auth/reset-password", new { token = "no-es-un-token", newPassword = "nueva-clave-456" });
        AssertError(garbage.Response, garbage.Body, HttpStatusCode.Unauthorized, "TOKEN_INVALID");
    }

    [Fact]
    public async Task Cambiar_contrasena_mantiene_la_sesion_actual_y_cierra_las_demas()
    {
        JsonElement current = await LoginAsync();
        JsonElement other = await LoginAsync();
        string access = current.GetProperty("accessToken").GetString()!;

        var wrong = await _api.SendAsync(ApiFixture.Request(HttpMethod.Post, "/api/auth/change-password",
            new { currentPassword = "no-es-la-clave", newPassword = "nueva-clave-456", refreshToken = current.GetProperty("refreshToken").GetString() },
            bearer: access));
        AssertError(wrong.Response, wrong.Body, HttpStatusCode.BadRequest, "VALIDATION_ERROR");

        var (changed, _) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Post, "/api/auth/change-password",
            new { currentPassword = ApiFixture.AdminPassword, newPassword = "nueva-clave-456", refreshToken = current.GetProperty("refreshToken").GetString() },
            bearer: access));
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);

        var (keep, kept) = await _api.PostAsync("/api/auth/refresh", new { refreshToken = current.GetProperty("refreshToken").GetString() });
        Assert.Equal(HttpStatusCode.OK, keep.StatusCode);
        var closed = await _api.PostAsync("/api/auth/refresh", new { refreshToken = other.GetProperty("refreshToken").GetString() });
        AssertError(closed.Response, closed.Body, HttpStatusCode.Unauthorized, "TOKEN_INVALID");

        var (restore, _) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Post, "/api/auth/change-password",
            new { currentPassword = "nueva-clave-456", newPassword = ApiFixture.AdminPassword },
            bearer: kept.GetProperty("accessToken").GetString()));
        Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
    }

    [Fact]
    public async Task Login_mas_de_10_intentos_por_correo_responde_429()
    {
        for (int i = 0; i < 10; i++)
        {
            var (response, _) = await _api.PostAsync("/api/auth/login", new { email = "bruto@clinica-a.pe", password = "x-" + i });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        var (blocked, body) = await _api.PostAsync("/api/auth/login", new { email = "bruto@clinica-a.pe", password = "x" });
        AssertError(blocked, body, HttpStatusCode.TooManyRequests, "TOO_MANY_ATTEMPTS");
        Assert.True(blocked.Headers.RetryAfter?.Delta?.TotalSeconds > 0, "429 con Retry-After");
    }

    [Fact]
    public async Task Forgot_password_mas_de_5_por_correo_responde_429()
    {
        for (int i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.OK, (await _api.PostAsync("/api/auth/forgot-password", new { email = "spam@clinica-a.pe" })).Response.StatusCode);
        var (blocked, body) = await _api.PostAsync("/api/auth/forgot-password", new { email = "spam@clinica-a.pe" });
        AssertError(blocked, body, HttpStatusCode.TooManyRequests, "TOO_MANY_ATTEMPTS");
    }

    // ---------------------------------------------------------------- formato de error

    [Fact]
    public async Task Json_roto_responde_400_BAD_INPUT()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = new StringContent("{\"email\": ", Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("X-Tenant", ApiFixture.Tenant);
        var (response, body) = await _api.SendAsync(request);
        AssertError(response, body, HttpStatusCode.BadRequest, "BAD_INPUT");
    }

    [Fact]
    public async Task Tipo_mal_formado_responde_400_BAD_INPUT_con_el_campo()
    {
        JsonElement session = await LoginAsync();
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/register")
        {
            Content = new StringContent("{\"email\":\"a@b.pe\",\"password\":\"12345678\",\"roles\":[\"ROLE_ADMIN\"],\"employeeId\":\"abc\"}",
                Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("X-Tenant", ApiFixture.Tenant);
        request.Headers.Authorization = new("Bearer", session.GetProperty("accessToken").GetString());
        var (response, body) = await _api.SendAsync(request);
        AssertError(response, body, HttpStatusCode.BadRequest, "BAD_INPUT");
        Assert.Equal("employeeId", body.GetProperty("errors")[0].GetProperty("field").GetString());
    }

    [Fact]
    public async Task Validacion_responde_400_VALIDATION_ERROR_con_errores_por_campo()
    {
        JsonElement session = await LoginAsync();
        var (response, body) = await _api.PostAsync("/api/admin/register",
            new { email = "no-es-correo", password = "corta", roles = Array.Empty<string>(), employeeId = (long?)null },
            bearer: session.GetProperty("accessToken").GetString());
        AssertError(response, body, HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        string[] fields = body.GetProperty("errors").EnumerateArray().Select(e => e.GetProperty("field").GetString()!).ToArray();
        Assert.Contains("email", fields);
        Assert.Contains("password", fields);
        Assert.Contains("roles", fields);
    }

    [Fact]
    public async Task Sin_sesion_ruta_inexistente_y_tenant_ajeno_usan_el_cuerpo_unico()
    {
        var anonymous = await _api.SendAsync(ApiFixture.Request(HttpMethod.Get, "/api/auth/me"));
        AssertError(anonymous.Response, anonymous.Body, HttpStatusCode.Unauthorized, "UNAUTHENTICATED");

        var expired = await _api.SendAsync(ApiFixture.Request(HttpMethod.Get, "/api/auth/me", bearer: "x.y.z"));
        AssertError(expired.Response, expired.Body, HttpStatusCode.Unauthorized, "TOKEN_INVALID");

        JsonElement session = await LoginAsync();
        string access = session.GetProperty("accessToken").GetString()!;
        var missing = await _api.SendAsync(ApiFixture.Request(HttpMethod.Get, "/api/no-existe", bearer: access));
        AssertError(missing.Response, missing.Body, HttpStatusCode.NotFound, "NOT_FOUND");

        var mismatch = await _api.SendAsync(ApiFixture.Request(HttpMethod.Get, "/api/auth/me", tenant: "otra-clinica", bearer: access));
        AssertError(mismatch.Response, mismatch.Body, HttpStatusCode.Forbidden, "TENANT_MISMATCH");
    }

    private async Task<string> RequestResetTokenAsync()
    {
        _api.ResetLimiter();
        var (response, _) = await _api.PostAsync("/api/auth/forgot-password", new { email = ApiFixture.AdminEmail });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        object? text = await _api.ScalarAsync(
            "SELECT text_body FROM platform.email_outbox WHERE kind = 'password_reset' AND to_email = @e ORDER BY created_at DESC LIMIT 1",
            ("e", ApiFixture.AdminEmail));
        Match link = Regex.Match((string)text!, @"https://vet-app\.test/clinica-a/reset-password\?token=([A-Za-z0-9_\-%]+)");
        Assert.True(link.Success, "el correo trae el enlace a /<empresa>/reset-password");
        return Uri.UnescapeDataString(link.Groups[1].Value);
    }
}

/// <summary>Superadmin: correo + contraseña + 2FA TOTP obligatorio, refresh rotativo y recuperación.</summary>
[Collection(ApiCollection.Name)]
public sealed class PlatformAuthTests
{
    private readonly ApiFixture _api;

    public PlatformAuthTests(ApiFixture api)
    {
        _api = api;
        _api.ResetLimiter();
    }

    private static string Code(string secret)
    {
        // Mismo algoritmo que la app de autenticación del teléfono (RFC 6238).
        string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (char c in secret)
        {
            buffer = (buffer << 5) | alphabet.IndexOf(c); bits += 5;
            if (bits >= 8) { bytes.Add((byte)((buffer >> (bits - 8)) & 0xFF)); bits -= 8; }
        }
        return TotpService.Compute(bytes.ToArray(), DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
    }

    [Fact]
    public async Task Dos_factores_obligatorio_refresh_rotativo_y_recuperacion()
    {
        // 1) Sin 2FA configurado no hay sesión: solo un token para configurarlo.
        var (first, login) = await _api.PostAsync("/api/platform/auth/login",
            new { email = " SUPER@vet.test ", password = ApiFixture.SuperPassword }, tenant: null);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.True(login.GetProperty("twoFactorSetupRequired").GetBoolean());
        Assert.Equal(JsonValueKind.Null, login.GetProperty("accessToken").ValueKind);
        string setupToken = login.GetProperty("setupToken").GetString()!;

        var (setup, secretBody) = await _api.PostAsync("/api/platform/auth/2fa/setup", new { setupToken }, tenant: null);
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
        string secret = secretBody.GetProperty("secret").GetString()!;

        var (activate, session) = await _api.PostAsync("/api/platform/auth/2fa/activate",
            new { setupToken, code = Code(secret) }, tenant: null);
        Assert.Equal(HttpStatusCode.OK, activate.StatusCode);
        Assert.False(string.IsNullOrEmpty(session.GetProperty("accessToken").GetString()));

        // 2) Desde ahora el código es obligatorio.
        var noCode = await _api.PostAsync("/api/platform/auth/login",
            new { email = ApiFixture.SuperEmail, password = ApiFixture.SuperPassword }, tenant: null);
        AuthFlowTests.AssertError(noCode.Response, noCode.Body, HttpStatusCode.Unauthorized, "TWO_FACTOR_REQUIRED");
        var badPassword = await _api.PostAsync("/api/platform/auth/login",
            new { email = ApiFixture.SuperEmail, password = "otra-clave-999", code = Code(secret) }, tenant: null);
        AuthFlowTests.AssertError(badPassword.Response, badPassword.Body, HttpStatusCode.Unauthorized, "INVALID_CREDENTIALS");

        var (ok, withCode) = await _api.PostAsync("/api/platform/auth/login",
            new { email = ApiFixture.SuperEmail, password = ApiFixture.SuperPassword, code = Code(secret) }, tenant: null);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        string access = withCode.GetProperty("accessToken").GetString()!;
        var (me, _) = await _api.SendAsync(ApiFixture.Request(HttpMethod.Get, "/api/platform/auth/me", tenant: null, bearer: access));
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        // 3) Refresh rotativo con detección de reuso.
        string refresh = withCode.GetProperty("refreshToken").GetString()!;
        var (rotated, next) = await _api.PostAsync("/api/platform/auth/refresh", new { refreshToken = refresh }, tenant: null);
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        var reuse = await _api.PostAsync("/api/platform/auth/refresh", new { refreshToken = refresh }, tenant: null);
        AuthFlowTests.AssertError(reuse.Response, reuse.Body, HttpStatusCode.Unauthorized, "TOKEN_INVALID");
        var family = await _api.PostAsync("/api/platform/auth/refresh",
            new { refreshToken = next.GetProperty("refreshToken").GetString() }, tenant: null);
        AuthFlowTests.AssertError(family.Response, family.Body, HttpStatusCode.Unauthorized, "TOKEN_INVALID");

        // 4) Recuperación: enlace al panel de superadmin; el reset no se salta el TOTP.
        var (forgot, _) = await _api.PostAsync("/api/platform/auth/forgot-password", new { email = ApiFixture.SuperEmail }, tenant: null);
        Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);
        object? text = await _api.ScalarAsync(
            "SELECT text_body FROM platform.email_outbox WHERE kind = 'password_reset' AND to_email = @e ORDER BY created_at DESC LIMIT 1",
            ("e", ApiFixture.SuperEmail));
        Match link = Regex.Match((string)text!, @"https://vet-admin\.test/reset-password\?token=([A-Za-z0-9_\-%]+)");
        Assert.True(link.Success);
        var (reset, _) = await _api.PostAsync("/api/platform/auth/reset-password",
            new { token = Uri.UnescapeDataString(link.Groups[1].Value), newPassword = "super-nueva-456" }, tenant: null);
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        var afterReset = await _api.PostAsync("/api/platform/auth/login",
            new { email = ApiFixture.SuperEmail, password = "super-nueva-456" }, tenant: null);
        AuthFlowTests.AssertError(afterReset.Response, afterReset.Body, HttpStatusCode.Unauthorized, "TWO_FACTOR_REQUIRED");
    }
}
