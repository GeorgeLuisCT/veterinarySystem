namespace VetSaas.Shared.Application;

/// <summary>
/// Catálogo único de códigos de error de la API (ADR 0003 §4). Viajan en <c>code</c> del cuerpo de error
/// <c>{code, message, errors, traceId}</c> y el frontend reacciona a ellos sin leer el texto.
/// </summary>
public static class ErrorCodes
{
    // ---- Comunes (ADR 0003) ----
    /// <summary>400: el cuerpo, una fecha o un número no se pueden leer (JSON roto o tipo mal formado).</summary>
    public const string BadInput = "BAD_INPUT";
    /// <summary>400: datos que se leen pero no cumplen las reglas de entrada.</summary>
    public const string ValidationError = "VALIDATION_ERROR";
    /// <summary>401: la petición no trae una sesión válida.</summary>
    public const string Unauthenticated = "UNAUTHENTICATED";
    /// <summary>401: credenciales incorrectas (mensaje genérico: no revela qué falló).</summary>
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    /// <summary>401: token de refresco, de recuperación o de configuración inválido, vencido o ya usado.</summary>
    public const string TokenInvalid = "TOKEN_INVALID";
    /// <summary>403: autenticado pero sin permiso.</summary>
    public const string Forbidden = "FORBIDDEN";
    /// <summary>403: la empresa de la URL (X-Tenant) no es la de la sesión.</summary>
    public const string TenantMismatch = "TENANT_MISMATCH";
    public const string NotFound = "NOT_FOUND";
    /// <summary>409: duplicado o conflicto de concurrencia.</summary>
    public const string Conflict = "CONFLICT";
    /// <summary>422: regla de negocio que depende del estado actual.</summary>
    public const string BusinessRule = "BUSINESS_RULE";
    public const string TooManyAttempts = "TOO_MANY_ATTEMPTS";
    public const string InternalError = "INTERNAL_ERROR";
    /// <summary>503: una dependencia (la base de datos) no responde; lo usa /health/ready.</summary>
    public const string ServiceUnavailable = "SERVICE_UNAVAILABLE";

    // ---- Sesión y cuentas ----
    public const string UserDisabled = "USER_DISABLED";
    public const string CompanySuspended = "COMPANY_SUSPENDED";
    public const string CompanyExpired = "COMPANY_EXPIRED";
    public const string SessionRevoked = "SESSION_REVOKED";
    public const string NoActiveBranch = "NO_ACTIVE_BRANCH";

    // ---- Plataforma (superadmin) ----
    public const string NotSuperAdmin = "NOT_SUPERADMIN";
    public const string PlatformOwnerOnly = "PLATFORM_OWNER_ONLY";
    public const string TwoFactorRequired = "TWO_FACTOR_REQUIRED";
    public const string TwoFactorInvalid = "TWO_FACTOR_INVALID";

    // ---- Planes y módulos ----
    public const string PlanLimit = "PLAN_LIMIT";
    public const string FeatureNotEnabled = "FEATURE_NOT_ENABLED";
    public const string QuotaExceeded = "QUOTA_EXCEEDED";

    // ---- Propios del dominio ----
    public const string InsufficientStock = "INSUFFICIENT_STOCK";
    public const string NotImplemented = "NOT_IMPLEMENTED";
    public const string RequestCancelled = "REQUEST_CANCELLED";
}

/// <summary>Error de un campo concreto (validación o entrada ilegible).</summary>
public sealed record FieldError(string Field, string Message);

/// <summary>Excepción que el middleware traduce al cuerpo único de error: estado HTTP, código del catálogo y mensaje.</summary>
public abstract class ApiException : Exception
{
    protected ApiException(string message) : base(message) { }
    public abstract int StatusCode { get; }
    /// <summary>Código estable del catálogo <see cref="ErrorCodes"/>.</summary>
    public abstract string Code { get; }
    /// <summary>Mensaje que se envía al cliente (por omisión, el de la excepción).</summary>
    public virtual string ClientMessage => Message;
    /// <summary>Errores por campo (solo validación).</summary>
    public virtual IReadOnlyList<FieldError>? Errors => null;
}

/// <summary>Error con estado y código explícitos.</summary>
public class CodedException : ApiException
{
    private readonly int _status;
    private readonly string _code;
    public CodedException(int status, string code, string message) : base(message)
    {
        _status = status;
        _code = code;
    }
    public override int StatusCode => _status;
    public override string Code => _code;
}

/// <summary>400 — la solicitud no cumple las reglas de entrada (sin campo concreto).</summary>
public class BadRequestException : ApiException
{
    public BadRequestException(string message) : base(message) { }
    public override int StatusCode => StatusCodes.Status400BadRequest;
    public override string Code => ErrorCodes.ValidationError;
}

/// <summary>400 — un argumento no es válido.</summary>
public class InvalidArgumentException : BadRequestException
{
    public InvalidArgumentException(string message) : base(message) { }
}

/// <summary>400 — validación de datos de entrada, con el detalle por campo.</summary>
public class ValidationFailedException : ApiException
{
    private readonly IReadOnlyList<FieldError>? _errors;
    public ValidationFailedException(string message, IReadOnlyList<FieldError>? errors = null) : base(message) => _errors = errors;
    public override int StatusCode => StatusCodes.Status400BadRequest;
    public override string Code => ErrorCodes.ValidationError;
    public override IReadOnlyList<FieldError>? Errors => _errors;
}

/// <summary>400 — el cuerpo o un parámetro no se puede leer.</summary>
public class BadInputException : ApiException
{
    private readonly IReadOnlyList<FieldError>? _errors;
    public BadInputException(string message, string? field = null) : base(message) =>
        _errors = string.IsNullOrEmpty(field) ? null : [new FieldError(field, message)];
    public override int StatusCode => StatusCodes.Status400BadRequest;
    public override string Code => ErrorCodes.BadInput;
    public override IReadOnlyList<FieldError>? Errors => _errors;
}

/// <summary>422 — no hay stock suficiente para la operación.</summary>
public class InsufficientStockException : ApiException
{
    public InsufficientStockException(string message) : base(message) { }
    public override int StatusCode => StatusCodes.Status422UnprocessableEntity;
    public override string Code => ErrorCodes.InsufficientStock;
}

/// <summary>401 — la petición no trae una sesión válida.</summary>
public class UnauthorizedException : ApiException
{
    public UnauthorizedException(string message = "Inicia sesión para continuar") : base(message) { }
    public override int StatusCode => StatusCodes.Status401Unauthorized;
    public override string Code => ErrorCodes.Unauthenticated;
}

/// <summary>401 — credenciales incorrectas. Siempre el mismo mensaje: no revela si existe la empresa, el correo o qué falló.</summary>
public class InvalidCredentialsException : ApiException
{
    public const string GenericMessage = "Correo o contraseña incorrectos";
    public InvalidCredentialsException() : base(GenericMessage) { }
    public override int StatusCode => StatusCodes.Status401Unauthorized;
    public override string Code => ErrorCodes.InvalidCredentials;
}

/// <summary>401 — token opaco (refresco, recuperación, configuración de 2FA) inválido, vencido o ya usado.</summary>
public class TokenInvalidException : ApiException
{
    public TokenInvalidException(string message = "El enlace o la sesión ya no es válido. Vuelve a intentarlo") : base(message) { }
    public override int StatusCode => StatusCodes.Status401Unauthorized;
    public override string Code => ErrorCodes.TokenInvalid;
}

/// <summary>403 — autenticado pero sin permiso. El cliente recibe siempre el mismo mensaje genérico.</summary>
public class ForbiddenException : ApiException
{
    public const string GenericMessage = "No tienes permisos para realizar esta acción";
    public ForbiddenException(string message = GenericMessage) : base(message) { }
    public override int StatusCode => StatusCodes.Status403Forbidden;
    public override string Code => ErrorCodes.Forbidden;
    public override string ClientMessage => GenericMessage;
}

/// <summary>404 — el recurso no existe (en la empresa actual).</summary>
public class NotFoundException : ApiException
{
    public NotFoundException(string message) : base(message) { }
    public override int StatusCode => StatusCodes.Status404NotFound;
    public override string Code => ErrorCodes.NotFound;
}

/// <summary>409 — duplicado o conflicto con el estado guardado.</summary>
public class ConflictException : ApiException
{
    public ConflictException(string message) : base(message) { }
    public override int StatusCode => StatusCodes.Status409Conflict;
    public override string Code => ErrorCodes.Conflict;
}

/// <summary>422 — regla de negocio que depende del estado actual.</summary>
public class BusinessRuleException : ApiException
{
    public BusinessRuleException(string message) : base(message) { }
    public override int StatusCode => StatusCodes.Status422UnprocessableEntity;
    public override string Code => ErrorCodes.BusinessRule;
}

/// <summary>429 — demasiados intentos; el middleware agrega <c>Retry-After</c>.</summary>
public class TooManyAttemptsException : ApiException
{
    public TooManyAttemptsException(string message, int retryAfterSeconds) : base(message) =>
        RetryAfterSeconds = Math.Max(1, retryAfterSeconds);
    public int RetryAfterSeconds { get; }
    public override int StatusCode => StatusCodes.Status429TooManyRequests;
    public override string Code => ErrorCodes.TooManyAttempts;
}

/// <summary>501 — la funcionalidad no está disponible en esta instalación.</summary>
public class NotImplementedApiException : ApiException
{
    public NotImplementedApiException(string message) : base(message) { }
    public override int StatusCode => StatusCodes.Status501NotImplemented;
    public override string Code => ErrorCodes.NotImplemented;
}
