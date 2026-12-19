using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Json;

namespace VetSaas.Shared.Middlewares;

/// <summary>Cuerpo único de todo error de la API (ADR 0003 §4).</summary>
public sealed record ApiError(string Code, string Message, IReadOnlyList<FieldError>? Errors, string TraceId);

/// <summary>
/// Traduce las excepciones al cuerpo único <c>{code, message, errors, traceId}</c> y las registra según la respuesta:
/// 4xx de entrada (400/404/409/422) como Information sin traza; 401/403/429 como Warning; 5xx como Error con traza.
/// </summary>
public sealed partial class ExceptionMiddleware
{
    private const string ConcurrencyMessage =
        "El registro fue modificado por otro usuario al mismo tiempo. Actualiza e intenta nuevamente";

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            ApiException api = Translate(exception);
            Log(context, api, exception);
            await WriteAsync(context, api.StatusCode, api.Code, api.ClientMessage, api.Errors,
                (api as TooManyAttemptsException)?.RetryAfterSeconds);
        }
    }

    public static async Task WriteAsync(HttpContext context, int status, string code, string message,
        IReadOnlyList<FieldError>? errors = null, int? retryAfterSeconds = null)
    {
        context.Response.Clear();
        context.Response.StatusCode = status;
        if (retryAfterSeconds is not null) context.Response.Headers.RetryAfter = retryAfterSeconds.Value.ToString();
        context.Response.ContentType = "application/json; charset=utf-8";
        var body = new ApiError(code, message, errors, context.TraceIdentifier);
        await context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonSetup.Options));
    }

    private void Log(HttpContext context, ApiException api, Exception original)
    {
        string path = context.Request.Path;
        int status = api.StatusCode;
        if (status >= 500)
            _logger.LogError(original, "Error inesperado en {Method} {Path} ({TraceId})", context.Request.Method, path,
                context.TraceIdentifier);
        else if (status is 401 or 403 or 429)
            _logger.LogWarning("{Code} ({Status}) en {Method} {Path}: {Message} [usuario {User}]", api.Code, status,
                context.Request.Method, path, original.Message,
                context.User.FindFirst("sub")?.Value ?? "anónimo");
        else
            _logger.LogInformation("{Code} ({Status}) en {Method} {Path}: {Message}", api.Code, status,
                context.Request.Method, path, original.Message);
    }

    /// <summary>Cualquier excepción → una <see cref="ApiException"/> con su estado y código del catálogo.</summary>
    public static ApiException Translate(Exception exception) => exception switch
    {
        ApiException api => api,
        BadHttpRequestException bad => FromBadRequest(bad),
        JsonException json => new BadInputException(JsonMessage(json), JsonField(json)),
        DbUpdateConcurrencyException => new ConflictException(ConcurrencyMessage),
        DbUpdateException { InnerException: PostgresException { SqlState: "40001" or "40P01" or "55P03" } } =>
            new ConflictException(ConcurrencyMessage),
        PostgresException { SqlState: "40001" or "40P01" or "55P03" } => new ConflictException(ConcurrencyMessage),
        // 23xxx: violación de integridad (duplicado, referencia inexistente, registro aún referenciado).
        DbUpdateException { InnerException: PostgresException { SqlState: { } state } }
            when state.StartsWith("23", StringComparison.Ordinal) =>
            new ConflictException("Uno o más valores violan restricciones de la base de datos (duplicado o referencia inexistente)"),
        OperationCanceledException => new CodedException(499, ErrorCodes.RequestCancelled, "La solicitud fue cancelada"),
        _ => new CodedException(StatusCodes.Status500InternalServerError, ErrorCodes.InternalError,
            "Ha ocurrido un error inesperado. Intenta nuevamente más tarde."),
    };

    /// <summary>
    /// Entrada ilegible: JSON roto, tipo mal formado en el cuerpo, o un parámetro de ruta/consulta que no se puede convertir.
    /// Se devuelve el campo cuando se conoce, sin detalles internos.
    /// </summary>
    private static ApiException FromBadRequest(BadHttpRequestException bad)
    {
        if (bad.InnerException is JsonException json)
            return new BadInputException(JsonMessage(json), JsonField(json));
        if (bad.StatusCode == StatusCodes.Status413PayloadTooLarge)
            return new CodedException(413, ErrorCodes.BadInput, "El cuerpo de la solicitud es demasiado grande");
        if (bad.StatusCode == StatusCodes.Status415UnsupportedMediaType)
            return new CodedException(415, ErrorCodes.BadInput, "El cuerpo debe enviarse como JSON (Content-Type: application/json)");

        Match parameter = ParameterName().Match(bad.Message);
        if (parameter.Success)
        {
            string field = parameter.Groups["name"].Value;
            return bad.Message.Contains("body", StringComparison.OrdinalIgnoreCase)
                ? new BadInputException("El cuerpo de la solicitud es obligatorio o no se puede leer", null)
                : new BadInputException($"El valor de «{field}» no tiene un formato válido", field);
        }
        return new BadInputException("La solicitud no se puede leer: revisa el formato de los datos enviados");
    }

    private static string JsonMessage(JsonException json)
    {
        string? field = JsonField(json);
        return string.IsNullOrEmpty(field)
            ? "El cuerpo de la solicitud no es un JSON válido"
            : $"El valor de «{field}» no tiene un formato válido";
    }

    /// <summary>«$.items[0].quantity» → «items[0].quantity».</summary>
    private static string? JsonField(JsonException json)
    {
        string? path = json.Path;
        if (string.IsNullOrEmpty(path) || path == "$") return null;
        return path.StartsWith("$.", StringComparison.Ordinal) ? path[2..] : path.TrimStart('$');
    }

    [GeneratedRegex("parameter \"(?:[^\" ]+ )?(?<name>[A-Za-z_][A-Za-z0-9_]*)\"")]
    private static partial Regex ParameterName();
}

/// <summary>
/// Respuestas de error que no pasan por una excepción (401/403 del esquema JWT, 404/405 del enrutamiento, 415…):
/// si salen sin cuerpo, se les escribe el cuerpo único.
/// </summary>
public static class EmptyErrorBodies
{
    public static IApplicationBuilder UseErrorBodiesForEmptyResponses(this IApplicationBuilder app) =>
        app.UseStatusCodePages(async statusContext =>
        {
            HttpContext context = statusContext.HttpContext;
            if (!context.Request.Path.StartsWithSegments("/api")) return;
            int status = context.Response.StatusCode;
            (string code, string message) = status switch
            {
                401 => (ErrorCodes.Unauthenticated, "Inicia sesión para continuar"),
                403 => (ErrorCodes.Forbidden, ForbiddenException.GenericMessage),
                404 => (ErrorCodes.NotFound, "Recurso no encontrado"),
                405 => (ErrorCodes.NotFound, "El método no está permitido en este recurso"),
                413 => (ErrorCodes.BadInput, "El cuerpo de la solicitud es demasiado grande"),
                415 => (ErrorCodes.BadInput, "El cuerpo debe enviarse como JSON (Content-Type: application/json)"),
                429 => (ErrorCodes.TooManyAttempts, "Demasiados intentos. Espera unos minutos"),
                >= 500 => (ErrorCodes.InternalError, "Ha ocurrido un error inesperado. Intenta nuevamente más tarde."),
                _ => (ErrorCodes.BadInput, "La solicitud no se puede procesar"),
            };
            await ExceptionMiddleware.WriteAsync(context, status, code, message);
        });
}
