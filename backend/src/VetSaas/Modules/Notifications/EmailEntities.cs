using System.ComponentModel.DataAnnotations.Schema;

namespace VetSaas.Modules.Notifications;

public enum EmailStatus { Pending, Sent, Dead }

/// <summary>
/// Correo en la bandeja de salida (<c>platform.email_outbox</c>). Se inserta en la misma transacción que el hecho que lo origina
/// y <see cref="EmailDispatcher"/> lo entrega con reintentos. Al terminar (Sent/Dead) se borra el cuerpo: puede llevar enlaces
/// de un solo uso.
/// </summary>
[Table("email_outbox")]
public class EmailMessage
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    /// <summary>Tipo de correo: <c>password_reset</c>, <c>password_changed</c>…</summary>
    public string Kind { get; set; } = "";
    /// <summary>Empresa que lo originó (null si es de la plataforma).</summary>
    public string? TenantSlug { get; set; }
    public string ToEmail { get; set; } = "";
    public string? ToName { get; set; }
    public string Subject { get; set; } = "";
    public string HtmlBody { get; set; } = "";
    public string TextBody { get; set; } = "";
    public EmailStatus Status { get; set; } = EmailStatus.Pending;
    public int Attempts { get; set; }
    public DateTime NextAttemptAt { get; set; } = DateTime.UtcNow;
    public DateTime? LockedUntil { get; set; }
    public string? LastError { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SentAt { get; set; }
    public string? ProviderMessageId { get; set; }
}
