using FluentValidation;
using FluentValidation.Results;
using VetSaas.Shared.Application;

namespace VetSaas.Shared.Infrastructure.Validation;

/// <summary>
/// Valida el cuerpo de tipo <typeparamref name="T"/> con su validador de FluentValidation antes de ejecutar el endpoint.
/// Responde 400 <c>VALIDATION_ERROR</c> con el primer mensaje en <c>message</c> y todos los campos en <c>errors</c>.
/// </summary>
public sealed class ValidationFilter<T> : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        T? body = context.Arguments.OfType<T>().FirstOrDefault();
        if (body is null)
            throw new BadInputException("El cuerpo de la solicitud es obligatorio o no se puede leer");

        IValidator<T>? validator = context.HttpContext.RequestServices.GetService<IValidator<T>>();
        if (validator is not null)
        {
            ValidationResult result = await validator.ValidateAsync(body, context.HttpContext.RequestAborted);
            if (!result.IsValid)
                throw new ValidationFailedException(result.Errors[0].ErrorMessage,
                    result.Errors.Select(e => new FieldError(FieldName(e.PropertyName), e.ErrorMessage)).ToList());
        }
        return await next(context);
    }

    /// <summary>«Items[0].Quantity» → «items[0].quantity», igual que los nombres del JSON.</summary>
    internal static string FieldName(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(part =>
            part.Length == 0 ? part : char.ToLowerInvariant(part[0]) + part[1..]));
}

public static class ValidationExtensions
{
    /// <summary>Valida el cuerpo <typeparamref name="T"/> del endpoint (requiere un AbstractValidator&lt;T&gt; registrado).</summary>
    public static RouteHandlerBuilder Validate<T>(this RouteHandlerBuilder builder) where T : class =>
        builder.AddEndpointFilter<ValidationFilter<T>>();
}
