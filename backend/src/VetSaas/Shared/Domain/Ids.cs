namespace VetSaas.Shared.Domain;

/// <summary>
/// Identificadores (ADR 0003 §8): UUID v7 generados por la aplicación, nunca por la base. Ordenables por tiempo, así los índices no se
/// fragmentan y «ordenar por id» sigue siendo «ordenar por creación».
/// </summary>
public static class Ids
{
    private static readonly object Gate = new();
    private static long _lastMs;

    /// <summary>
    /// UUID v7 monótono dentro del proceso: dos ids pedidos en el mismo milisegundo llevan milisegundos crecientes, así las filas
    /// guardadas en un mismo <c>SaveChanges</c> (líneas de una venta, detalles) conservan el orden en que se crearon.
    /// </summary>
    public static Guid New()
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        long ms;
        lock (Gate)
        {
            ms = now > _lastMs ? now : _lastMs + 1;
            _lastMs = ms;
        }
        return Guid.CreateVersion7(DateTimeOffset.FromUnixTimeMilliseconds(ms));
    }

    /// <summary>Hay un id de verdad (no nulo ni <see cref="Guid.Empty"/>); reemplaza al antiguo <c>id is &gt; 0</c>.</summary>
    public static bool Has(Guid? id) => id is { } value && value != Guid.Empty;
}
