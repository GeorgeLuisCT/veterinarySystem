using System.Collections.Concurrent;
using VetSaas.Shared.Application;

namespace VetSaas.Shared.Infrastructure.Security;

/// <summary>
/// Límite de intentos por clave (IP, usuario, documento…) en una ventana deslizante en memoria, por instancia.
/// Frena fuerza bruta y enumeración en el login y en el portal público; no autoriza nada.
/// </summary>
public sealed class AttemptLimiter
{
    private readonly ConcurrentDictionary<string, Queue<DateTime>> _attempts = new();

    /// <summary>Registra un intento; 429 con <paramref name="message"/> si ya hubo <paramref name="maxAttempts"/> en la ventana.</summary>
    public void Check(string key, int maxAttempts, TimeSpan window,
        string message = "Demasiados intentos. Espera unos minutos antes de volver a intentarlo.")
    {
        DateTime now = DateTime.UtcNow, threshold = now - window;
        Queue<DateTime> queue = _attempts.GetOrAdd(key, _ => new Queue<DateTime>());
        lock (queue)
        {
            while (queue.Count > 0 && queue.Peek() < threshold) queue.Dequeue();
            if (queue.Count >= maxAttempts)
                throw new StatusException(StatusCodes.Status429TooManyRequests, message);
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
}
