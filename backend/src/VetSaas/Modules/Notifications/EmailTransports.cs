using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace VetSaas.Modules.Notifications;

public sealed record SendResult(bool Ok, bool Permanent, string? Error, string? ProviderId)
{
    public static SendResult Success(string? id = null) => new(true, false, null, id);
    public static SendResult Transient(string error) => new(false, false, error, null);
    public static SendResult Fatal(string error) => new(false, true, error, null);
}

/// <summary>Proveedor de correo: <c>Console</c>, <c>Smtp</c> o <c>Resend</c> (<c>Email:Provider</c>).</summary>
public interface IEmailTransport
{
    string Name { get; }
    Task<SendResult> SendAsync(EmailMessage message, CancellationToken ct);
}

public static class EmailConfig
{
    public const string Console = "console";
    public const string Smtp = "smtp";
    public const string Resend = "resend";

    public static string From(IConfiguration c) =>
        c["Email:From"] is { Length: > 0 } from ? from : "Gaedet Vet <no-reply@vet.gaedet.com>";

    /// <summary>Proveedor efectivo: <c>Email:Provider</c>; si falta, Console (desarrollo).</summary>
    public static string Provider(IConfiguration c) =>
        (c["Email:Provider"] ?? "").Trim().ToLowerInvariant() switch
        {
            Smtp => Smtp,
            Resend => Resend,
            _ => Console,
        };
}

/// <summary>
/// Desarrollo: escribe el correo en el log en vez de enviarlo. Fuera de Development falla sin registrar el cuerpo
/// (contiene enlaces de un solo uso), para que nadie crea que se envió.
/// </summary>
public sealed class ConsoleEmailTransport : IEmailTransport
{
    private readonly ILogger<ConsoleEmailTransport> _logger;
    private readonly IHostEnvironment _env;

    public ConsoleEmailTransport(ILogger<ConsoleEmailTransport> logger, IHostEnvironment env)
    {
        _logger = logger;
        _env = env;
    }

    public string Name => EmailConfig.Console;

    public Task<SendResult> SendAsync(EmailMessage m, CancellationToken ct)
    {
        if (!_env.IsDevelopment() && !_env.IsEnvironment("Testing"))
            return Task.FromResult(SendResult.Fatal("Proveedor de correo Console fuera de desarrollo: configura Email:Provider (Smtp o Resend)"));
        _logger.LogWarning("[correo de desarrollo] {Kind} → {To}: {Subject}\n{Text}", m.Kind, m.ToEmail, m.Subject, m.TextBody);
        return Task.FromResult(SendResult.Success("console"));
    }
}

public sealed class SmtpEmailTransport : IEmailTransport
{
    private readonly IConfiguration _config;

    public SmtpEmailTransport(IConfiguration config) => _config = config;

    public string Name => EmailConfig.Smtp;

    public async Task<SendResult> SendAsync(EmailMessage m, CancellationToken ct)
    {
        string? host = _config["Email:Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host)) return SendResult.Fatal("Email:Smtp:Host no configurado");
        int port = _config.GetValue("Email:Smtp:Port", 587);
        SecureSocketOptions security = (_config["Email:Smtp:Security"] ?? "starttls").ToLowerInvariant() switch
        {
            "none" => SecureSocketOptions.None,
            "ssl" => SecureSocketOptions.SslOnConnect,
            _ => SecureSocketOptions.StartTls,
        };

        try
        {
            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(EmailConfig.From(_config)));
            message.To.Add(new MailboxAddress(m.ToName ?? "", m.ToEmail));
            message.Subject = m.Subject;
            message.Body = new BodyBuilder { HtmlBody = m.HtmlBody, TextBody = m.TextBody }.ToMessageBody();

            using var client = new SmtpClient { Timeout = 20_000 };
            await client.ConnectAsync(host, port, security, ct);
            string? user = _config["Email:Smtp:User"];
            if (!string.IsNullOrEmpty(user))
                await client.AuthenticateAsync(user, _config["Email:Smtp:Password"] ?? "", ct);
            string response = await client.SendAsync(message, ct);
            await client.DisconnectAsync(true, ct);
            return SendResult.Success(response.Length > 150 ? response[..150] : response);
        }
        catch (SmtpCommandException e) when ((int)e.StatusCode >= 500)
        {
            return SendResult.Fatal($"SMTP {(int)e.StatusCode}: {e.Message}");
        }
        catch (AuthenticationException e)
        {
            return SendResult.Fatal($"SMTP autenticación: {e.Message}");
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            return SendResult.Transient($"SMTP: {e.Message}");
        }
    }
}

public sealed class ResendEmailTransport : IEmailTransport
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public ResendEmailTransport(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    public string Name => EmailConfig.Resend;

    public async Task<SendResult> SendAsync(EmailMessage m, CancellationToken ct)
    {
        string key = _config["Email:Resend:ApiKey"] ?? "";
        if (string.IsNullOrWhiteSpace(key)) return SendResult.Fatal("Email:Resend:ApiKey no configurada");

        string baseUrl = (_config["Email:Resend:BaseUrl"] is { Length: > 0 } b ? b : "https://api.resend.com").TrimEnd('/');
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        // Un reintento tras un timeout no duplica el correo.
        request.Headers.TryAddWithoutValidation("Idempotency-Key", m.Id.ToString());
        request.Content = JsonContent.Create(new
        {
            from = EmailConfig.From(_config),
            to = new[] { m.ToName is { Length: > 0 } ? $"{m.ToName.Replace("\"", "")} <{m.ToEmail}>" : m.ToEmail },
            subject = m.Subject,
            html = m.HtmlBody,
            text = m.TextBody,
        });

        try
        {
            using HttpResponseMessage response = await _http.SendAsync(request, ct);
            string body = await response.Content.ReadAsStringAsync(ct);
            if (response.IsSuccessStatusCode)
            {
                string? id = null;
                try { id = System.Text.Json.JsonDocument.Parse(body).RootElement.GetProperty("id").GetString(); }
                catch (Exception) { /* el id del proveedor es opcional */ }
                return SendResult.Success(id);
            }
            string error = $"Resend {(int)response.StatusCode}: {(body.Length > 200 ? body[..200] : body)}";
            bool transient = response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout
                             || (int)response.StatusCode >= 500;
            return transient ? SendResult.Transient(error) : SendResult.Fatal(error);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            return SendResult.Transient($"Resend inaccesible: {e.Message}");
        }
    }
}

public sealed class EmailTransportSelector
{
    private readonly IConfiguration _config;
    private readonly IServiceProvider _services;

    public EmailTransportSelector(IConfiguration config, IServiceProvider services)
    {
        _config = config;
        _services = services;
    }

    public IEmailTransport Current => EmailConfig.Provider(_config) switch
    {
        EmailConfig.Resend => _services.GetRequiredService<ResendEmailTransport>(),
        EmailConfig.Smtp => _services.GetRequiredService<SmtpEmailTransport>(),
        _ => _services.GetRequiredService<ConsoleEmailTransport>(),
    };
}
