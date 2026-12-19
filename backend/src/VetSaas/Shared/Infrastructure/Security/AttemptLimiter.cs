using System.Collections.Concurrent;
using VetSaas.Shared.Application;

namespace VetSaas.Shared.Infrastructure.Security;

/// <summary>
/// Límite de intentos por clave (IP, correo, documento…) en una ventana deslizante en memoria, por instancia.
/// Frena fuerza bruta y enumeración en el login, la recuperación de contraseña y el portal público; no autoriza nada.
/// Al pasarse responde 429 <c>TOO_MANY_ATTEMPTS</c> con <c>Retry-After</c>.
/// </summary>
public sealed class AttemptLimiter
{
    public const string DefaultMessage = "Demasiados intentos. Espera unos minutos antes de volver a intentarlo.";

    private readonly ConcurrentDictionary<string, Queue<DateTime>> _attempts = new();

    /// <summary>Registra un intento; 429 con <paramref name="message"/> si ya hubo <paramref name="maxAttempts"/> en la ventana.</summary>
    public void Check(string key, int maxAttempts, TimeSpan window, string message = DefaultMessage)
    {
        DateTime now = DateTime.UtcNow, threshold = now - window;
        Queue<DateTime> queue = _attempts.GetOrAdd(key, _ => new Queue<DateTime>());
        lock (queue)
        {
            while (queue.Count > 0 && queue.Peek() < threshold) queue.Dequeue();
            if (queue.Count >= maxAttempts)
            {
                int retryAfter = (int)Math.Ceiling((queue.Peek() + window - now).TotalSeconds);
                throw new TooManyAttemptsException(message, retryAfter);
            }
            queue.Enqueue(now);
        }
        if (_attempts.Count > 10_000)
        {
            foreach ((string k, Queue<DateTime> q) in _attempts)
            {
                bool stale;
                lock (q) stale = q.Count == 0 || q.Last() < threshold;
                if (stale) _attempts.TryRemove(k, out _);
            }
        }
    }

    /// <summary>Limpia el contador de una clave tras un acceso exitoso.</summary>
    public void Reset(string key) => _attempts.TryRemove(key, out _);

    /// <summary>Borra todos los contadores (solo pruebas).</summary>
    internal void Clear() => _attempts.Clear();
}
