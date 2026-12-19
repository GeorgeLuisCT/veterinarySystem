using Microsoft.EntityFrameworkCore;

namespace VetSaas.Modules.Notifications;

public sealed record EmailContent(string Subject, string Html, string Text);

/// <summary>
/// Envío de correo transaccional (ADR 0003 §3). Solo <b>encola</b> en <c>platform.email_outbox</c>, en la conexión y la
/// transacción del contexto que se le pasa: el correo se guarda o se descarta junto con el hecho que lo origina.
/// La entrega la hace <see cref="EmailDispatcher"/> en segundo plano.
/// </summary>
public interface IEmailSender
{
    /// <summary>Inserta el correo en la bandeja de salida usando la conexión (y la transacción abierta, si hay) de <paramref name="db"/>.</summary>
    Task<Guid> EnqueueAsync(DbContext db, string kind, string toEmail, string? toName, EmailContent content,
        string? tenantSlug = null, CancellationToken ct = default);

    /// <summary>Avisa al despachador de que hay correo nuevo (llamar después de confirmar la transacción).</summary>
    void Wake();
}

/// <summary>Señal compartida con el despachador para despertarlo sin esperar al sondeo.</summary>
public sealed class EmailSignal
{
    private readonly SemaphoreSlim _semaphore = new(0, 1);
    public void Set() { try { _semaphore.Release(); } catch (SemaphoreFullException) { } }
    public Task WaitAsync(TimeSpan timeout, CancellationToken ct) => _semaphore.WaitAsync(timeout, ct);
}

public sealed class OutboxEmailSender : IEmailSender
{
    private readonly EmailSignal _signal;

    public OutboxEmailSender(EmailSignal signal) => _signal = signal;

    public async Task<Guid> EnqueueAsync(DbContext db, string kind, string toEmail, string? toName, EmailContent content,
        string? tenantSlug = null, CancellationToken ct = default)
    {
        Guid id = Guid.CreateVersion7();
        DateTime now = DateTime.UtcNow;
        // SQL explícito con la tabla calificada: sirve igual desde el contexto de plataforma que desde el de una empresa
        // (cuyo search_path apunta a su schema), y entra en la transacción que esté abierta en esa conexión.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO platform.email_outbox
                (id, kind, tenant_slug, to_email, to_name, subject, html_body, text_body, status, attempts, next_attempt_at, created_at)
            VALUES ({id}, {kind}, {tenantSlug}, {toEmail}, {toName}, {content.Subject}, {content.Html}, {content.Text},
                    'Pending', 0, {now}, {now})
            """, ct);
        return id;
    }

    public void Wake() => _signal.Set();
}
