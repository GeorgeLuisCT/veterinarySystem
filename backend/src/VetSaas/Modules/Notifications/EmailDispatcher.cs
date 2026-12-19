using Microsoft.EntityFrameworkCore;
using VetSaas.Shared.Infrastructure.Persistence;

namespace VetSaas.Modules.Notifications;

/// <summary>
/// Entrega la bandeja de salida con reintentos y espera creciente (30 s → 2 min → 10 min → 1 h → 4 h). Tras 6 intentos,
/// o ante un error permanente del proveedor, el correo queda <c>Dead</c>. Seguro con varias réplicas (FOR UPDATE SKIP LOCKED).
/// </summary>
public sealed class EmailDispatcher : BackgroundService
{
    public const int MaxAttempts = 6;
    private static readonly TimeSpan[] Backoff =
    [
        TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(10), TimeSpan.FromHours(1), TimeSpan.FromHours(4),
    ];

    private readonly IServiceScopeFactory _scopes;
    private readonly EmailSignal _signal;
    private readonly IConfiguration _config;
    private readonly ILogger<EmailDispatcher> _logger;

    public EmailDispatcher(IServiceScopeFactory scopes, EmailSignal signal, IConfiguration config, ILogger<EmailDispatcher> logger)
    {
        _scopes = scopes;
        _signal = signal;
        _config = config;
        _logger = logger;
    }

    public static TimeSpan DelayAfter(int attempts) => Backoff[Math.Min(Math.Max(attempts, 1), Backoff.Length) - 1];

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        if (!_config.GetValue("Email:DispatcherEnabled", true))
        {
            _logger.LogInformation("Despachador de correo desactivado (Email:DispatcherEnabled=false)");
            return;
        }
        try { await Task.Delay(TimeSpan.FromSeconds(3), stop); }
        catch (OperationCanceledException) { return; }

        while (!stop.IsCancellationRequested)
        {
            try
            {
                while (await ProcessBatchAsync(stop) > 0) { }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { break; }
            catch (Exception e)
            {
                _logger.LogError(e, "Fallo del despachador de correo");
            }
            try { await _signal.WaitAsync(TimeSpan.FromSeconds(15), stop); }
            catch (OperationCanceledException) { break; }
        }
    }

    /// <summary>Envía un lote de hasta 10 correos pendientes; devuelve cuántos tomó.</summary>
    public async Task<int> ProcessBatchAsync(CancellationToken ct)
    {
        await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var selector = scope.ServiceProvider.GetRequiredService<EmailTransportSelector>();

        List<Guid> ids = await db.Database.SqlQuery<Guid>($"""
            UPDATE platform.email_outbox SET locked_until = now() + interval '2 minutes'
            WHERE id IN (
                SELECT id FROM platform.email_outbox
                WHERE status = 'Pending' AND next_attempt_at <= now() AND (locked_until IS NULL OR locked_until < now())
                ORDER BY next_attempt_at LIMIT 10 FOR UPDATE SKIP LOCKED)
            RETURNING id AS "Value"
            """).ToListAsync(ct);
        if (ids.Count == 0) return 0;

        List<EmailMessage> batch = await db.EmailOutbox.Where(m => ids.Contains(m.Id)).ToListAsync(ct);
        IEmailTransport transport = selector.Current;
        foreach (EmailMessage m in batch)
        {
            SendResult result;
            try { result = await transport.SendAsync(m, ct); }
            catch (Exception e) when (!ct.IsCancellationRequested) { result = SendResult.Transient(e.Message); }

            m.Attempts++;
            m.LockedUntil = null;
            if (result.Ok)
            {
                m.Status = EmailStatus.Sent;
                m.SentAt = DateTime.UtcNow;
                m.ProviderMessageId = result.ProviderId;
                m.LastError = null;
                Purge(m);
                _logger.LogInformation("Correo {Kind} enviado (id {Id}, {Transport})", m.Kind, m.Id, transport.Name);
            }
            else if (result.Permanent || m.Attempts >= MaxAttempts)
            {
                m.Status = EmailStatus.Dead;
                m.LastError = result.Error;
                Purge(m);
                _logger.LogError("Correo {Kind} descartado (id {Id}) tras {Attempts} intento(s): {Error}", m.Kind, m.Id,
                    m.Attempts, result.Error);
            }
            else
            {
                m.NextAttemptAt = DateTime.UtcNow + DelayAfter(m.Attempts);
                m.LastError = result.Error;
                _logger.LogWarning("Correo {Kind} (id {Id}) falló, reintento en {Delay}: {Error}", m.Kind, m.Id,
                    DelayAfter(m.Attempts), result.Error);
            }
            await db.SaveChangesAsync(CancellationToken.None);
        }
        return batch.Count;
    }

    private static void Purge(EmailMessage m)
    {
        m.HtmlBody = "";
        m.TextBody = "";
    }
}
