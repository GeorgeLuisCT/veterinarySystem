using Microsoft.EntityFrameworkCore;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;

namespace VetSaas.Shared.Infrastructure;

/// <summary>
/// Salud (ADR 0003 §10): <c>/health</c> = proceso vivo; <c>/health/ready</c> = la base responde a una consulta trivial en menos de 2 s
/// (200) o 503 <c>SERVICE_UNAVAILABLE</c> con el cuerpo de error único. También bajo <c>/api/</c> para comprobarlo a través del proxy.
/// </summary>
public static class HealthEndpoints
{
    public static readonly TimeSpan ReadyTimeout = TimeSpan.FromSeconds(2);

    public static void MapHealthEndpoints(this WebApplication app)
    {
        foreach (string prefix in new[] { "", "/api" })
        {
            app.MapGet(prefix + "/health", () => Results.Ok(new { status = "ok" })).ExcludeFromDescription();
            app.MapGet(prefix + "/health/ready", ReadyAsync).ExcludeFromDescription();
        }
    }

    private static async Task<IResult> ReadyAsync(PlatformDbContext db, ILoggerFactory logs, CancellationToken requestAborted)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(requestAborted);
        timeout.CancelAfter(ReadyTimeout);
        try
        {
            await db.Database.ExecuteSqlRawAsync("SELECT 1", timeout.Token);
            return Results.Ok(new { status = "ready" });
        }
        catch (Exception e) when (!requestAborted.IsCancellationRequested)
        {
            logs.CreateLogger("Health").LogWarning(e, "La base de datos no responde (/health/ready)");
            throw new CodedException(StatusCodes.Status503ServiceUnavailable, ErrorCodes.ServiceUnavailable,
                "El servicio no está listo: la base de datos no responde");
        }
    }
}
