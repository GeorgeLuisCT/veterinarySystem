using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing.Patterns;
using VetSaas.Shared.Application;

namespace VetSaas.Shared.Infrastructure.Http;

/// <summary>
/// Los ids van en la ruta como <c>{id:guid}</c> (ADR 0003 §8): un texto que no es un UUID no encaja en ninguna ruta y el enrutador
/// respondería 404. Para que el cliente sepa que el problema es el formato (y no que el registro no exista), la ruta de respaldo
/// de <c>/api</c> pregunta aquí: si la petición tiene la forma de una ruta con id pero ese segmento no es un UUID, responde
/// 400 <c>BAD_INPUT</c> con el nombre del parámetro.
/// </summary>
public sealed class MalformedIdRoutes
{
    private sealed record Shape(string Method, Regex Pattern, string[] GuidParameters);

    private readonly List<Shape> _shapes = [];

    public MalformedIdRoutes(IEnumerable<Endpoint> endpoints)
    {
        foreach (RouteEndpoint endpoint in endpoints.OfType<RouteEndpoint>())
        {
            RoutePattern pattern = endpoint.RoutePattern;
            var guidNames = new List<string>();
            var regex = new System.Text.StringBuilder("^");
            foreach (RoutePatternPathSegment segment in pattern.PathSegments)
            {
                regex.Append('/');
                foreach (RoutePatternPart part in segment.Parts)
                {
                    switch (part)
                    {
                        case RoutePatternLiteralPart literal:
                            regex.Append(Regex.Escape(literal.Content));
                            break;
                        case RoutePatternSeparatorPart separator:
                            regex.Append(Regex.Escape(separator.Content));
                            break;
                        case RoutePatternParameterPart parameter when parameter.IsCatchAll:
                            regex.Append(".*");
                            break;
                        case RoutePatternParameterPart parameter
                            when parameter.ParameterPolicies.Any(p => p.Content == "guid"):
                            regex.Append("(?<").Append(GroupName(guidNames.Count)).Append(">[^/]+)");
                            guidNames.Add(parameter.Name);
                            break;
                        default:
                            regex.Append("[^/]+");
                            break;
                    }
                }
            }
            if (guidNames.Count == 0) continue;
            regex.Append("/?$");
            IEnumerable<string> methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["*"];
            foreach (string method in methods)
                _shapes.Add(new Shape(method, new Regex(regex.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
                    guidNames.ToArray()));
        }
    }

    private static string GroupName(int index) => "g" + index;

    /// <summary>Si la petición es una ruta con id cuyo id no es un UUID, lanza 400 <c>BAD_INPUT</c> con el nombre del campo.</summary>
    public void ThrowIfMalformed(HttpRequest request)
    {
        string path = request.Path.Value ?? "";
        foreach (Shape shape in _shapes)
        {
            if (shape.Method != "*" && !string.Equals(shape.Method, request.Method, StringComparison.OrdinalIgnoreCase)) continue;
            Match match = shape.Pattern.Match(path);
            if (!match.Success) continue;
            for (int i = 0; i < shape.GuidParameters.Length; i++)
            {
                if (Guid.TryParse(match.Groups[GroupName(i)].Value, out _)) continue;
                string field = shape.GuidParameters[i];
                throw new BadInputException($"El valor de «{field}» no es un identificador válido", field);
            }
        }
    }
}
