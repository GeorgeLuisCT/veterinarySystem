using System.Net;

namespace VetSaas.Modules.Notifications;

/// <summary>Plantillas de correo transaccional, en español.</summary>
public static class EmailTemplates
{
    public const string PasswordResetKind = "password_reset";
    public const string PasswordChangedKind = "password_changed";

    public static EmailContent PasswordReset(string name, string place, string link, int validMinutes)
    {
        string n = WebUtility.HtmlEncode(FirstName(name));
        string p = WebUtility.HtmlEncode(place);
        string l = WebUtility.HtmlEncode(link);
        string html = Layout($"""
            <p>Hola{(n.Length > 0 ? " " + n : "")},</p>
            <p>Recibimos una solicitud para restablecer la contraseña de tu cuenta en <b>{p}</b>.</p>
            <p style="margin:24px 0"><a href="{l}" style="background:#0f766e;color:#fff;padding:12px 22px;border-radius:8px;text-decoration:none;font-weight:600">Crear nueva contraseña</a></p>
            <p>El enlace vence en {validMinutes} minutos y solo puede usarse una vez.</p>
            <p style="color:#475569;font-size:13px">Si el botón no funciona, copia esta dirección en tu navegador:<br>{l}</p>
            <p style="color:#475569;font-size:13px">Si no fuiste tú, ignora este correo: tu contraseña actual sigue siendo la misma.</p>
            """);
        string text = $"Hola{(FirstName(name).Length > 0 ? " " + FirstName(name) : "")},\n\n" +
                      $"Recibimos una solicitud para restablecer la contraseña de tu cuenta en {place}.\n" +
                      $"Crea una nueva aquí (vence en {validMinutes} minutos, un solo uso):\n{link}\n\n" +
                      "Si no fuiste tú, ignora este correo: tu contraseña actual sigue siendo la misma.";
        return new EmailContent("Restablece tu contraseña de Gaedet Vet", html, text);
    }

    public static EmailContent PasswordChanged(string name, string place)
    {
        string n = WebUtility.HtmlEncode(FirstName(name));
        string html = Layout($"""
            <p>Hola{(n.Length > 0 ? " " + n : "")},</p>
            <p>La contraseña de tu cuenta en <b>{WebUtility.HtmlEncode(place)}</b> fue cambiada y cerramos tus sesiones abiertas.</p>
            <p>Si no fuiste tú, avisa de inmediato al administrador.</p>
            """);
        string text = $"Hola{(FirstName(name).Length > 0 ? " " + FirstName(name) : "")},\n\n" +
                      $"La contraseña de tu cuenta en {place} fue cambiada y cerramos tus sesiones abiertas.\n" +
                      "Si no fuiste tú, avisa de inmediato al administrador.";
        return new EmailContent("Tu contraseña de Gaedet Vet fue cambiada", html, text);
    }

    private static string FirstName(string name) =>
        string.IsNullOrWhiteSpace(name) ? "" : name.Trim().Split(' ')[0];

    private static string Layout(string body) => $"""
        <!doctype html><html lang="es"><body style="margin:0;background:#f1f5f9;font-family:Arial,Helvetica,sans-serif;color:#0f172a">
        <div style="max-width:520px;margin:0 auto;padding:24px">
        <div style="background:#fff;border-radius:12px;padding:28px;line-height:1.55;font-size:15px">
        <div style="font-weight:700;font-size:18px;margin-bottom:16px;color:#0f766e">Gaedet Vet</div>
        {body}
        </div></div></body></html>
        """;
}

/// <summary>URLs base de los enlaces de correo, por configuración (<c>App:BaseUrl</c> y <c>App:AdminBaseUrl</c>).</summary>
public sealed class AppLinks
{
    private readonly IConfiguration _config;
    private readonly IHostEnvironment _env;

    public AppLinks(IConfiguration config, IHostEnvironment env)
    {
        _config = config;
        _env = env;
    }

    /// <summary><c>https://vet-app.gaedet.com/&lt;empresa&gt;/reset-password?token=…</c>; null si falta la URL base fuera de desarrollo.</summary>
    public string? AppResetPassword(string tenantSlug, string token) =>
        Base("App:BaseUrl", "http://localhost:3100") is { } b
            ? $"{b}/{tenantSlug}/reset-password?token={Uri.EscapeDataString(token)}"
            : null;

    /// <summary><c>https://vet-admin.gaedet.com/reset-password?token=…</c></summary>
    public string? AdminResetPassword(string token) =>
        Base("App:AdminBaseUrl", "http://localhost:3102") is { } b
            ? $"{b}/reset-password?token={Uri.EscapeDataString(token)}"
            : null;

    private string? Base(string key, string developmentDefault)
    {
        string? value = _config[key]?.Trim().TrimEnd('/');
        if (!string.IsNullOrEmpty(value)) return value;
        return _env.IsProduction() ? null : developmentDefault;
    }
}
