using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VetSaas.Shared.Infrastructure.Json;

/// <summary>
/// Instantes en JSON (ADR 0003 §5, docs/zona-horaria.md):
/// <list type="bullet">
/// <item>Al escribir: un <see cref="DateTime"/> UTC (todo lo leído de la base) sale como ISO 8601 con «Z»
/// (<c>2026-01-31T15:30:00Z</c>); uno sin zona (hora de pared calculada en el servidor) sale sin zona.</item>
/// <item>Al leer: con «Z» u offset se convierte a UTC; sin zona (<c>2026-01-31T10:30</c>, lo que manda un campo de fecha y hora)
/// es la hora de pared de la sucursal de la sesión (sin sesión, la zona por defecto) y se convierte a UTC. El resultado siempre
/// tiene <see cref="DateTimeKind.Utc"/>.</item>
/// </list>
/// </summary>
public sealed class UtcDateTimeConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string? text = reader.GetString();
        if (string.IsNullOrWhiteSpace(text)) throw new JsonException("Fecha y hora vacía.");
        return Instants.ParseToUtc(text) ?? throw new JsonException($"Fecha y hora inválida: '{text}'.");
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options) =>
        writer.WriteStringValue(Instants.Format(value));
}

/// <summary>Conversión de texto ⇄ instante con la regla de <see cref="UtcDateTimeConverter"/>.</summary>
public static class Instants
{
    private static readonly System.Text.RegularExpressions.Regex HasOffset =
        new(@"(Z|z|[+-]\d{2}(:?\d{2})?)$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Texto ISO → UTC. Sin zona se toma como hora de pared de la sucursal de la sesión. Null si no es una fecha.</summary>
    public static DateTime? ParseToUtc(string text) => ParseToUtc(text, LocalToUtc);

    /// <summary>
    /// Igual, pero la hora de pared sin zona se convierte con <paramref name="wallToUtc"/>: así el portal público la interpreta en la zona
    /// de la sede elegida y no en la de la sesión (que ahí no existe).
    /// </summary>
    public static DateTime? ParseToUtc(string text, Func<DateTime, DateTime> wallToUtc)
    {
        string v = text.Trim();
        bool withOffset = v.Contains('T') && HasOffset.IsMatch(v);
        if (withOffset)
            return DateTimeOffset.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset dto)
                ? dto.UtcDateTime : null;
        if (!DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime wall)) return null;
        return wallToUtc(DateTime.SpecifyKind(wall, DateTimeKind.Unspecified));
    }

    /// <summary>Hora de pared (sin zona) de la sucursal de la petición actual → UTC. Valores UTC o locales se normalizan.</summary>
    public static DateTime LocalToUtc(DateTime value)
    {
        if (value.Kind == DateTimeKind.Utc) return value;
        if (value.Kind == DateTimeKind.Local) return value.ToUniversalTime();
        return TimeZoneInfo.ConvertTimeToUtc(value, RequestZone());
    }

    public static string Format(DateTime value)
    {
        if (value.Kind == DateTimeKind.Local) value = value.ToUniversalTime();
        string format = value.Ticks % TimeSpan.TicksPerSecond == 0 ? "yyyy-MM-dd'T'HH:mm:ss" : "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF";
        string text = value.ToString(format, CultureInfo.InvariantCulture);
        return value.Kind == DateTimeKind.Utc ? text + "Z" : text;
    }

    /// <summary>Zona de la sucursal de la sesión de la petición en curso; sin petición o sin sesión, la zona por defecto.</summary>
    private static TimeZoneInfo RequestZone()
    {
        HttpContext? http = new HttpContextAccessor().HttpContext;
        var clock = http?.RequestServices.GetService(typeof(Time.IBranchClock)) as Time.IBranchClock;
        return clock?.ZoneOf(clock.CurrentBranchId) ?? Time.TimeZones.Default;
    }
}

/// <summary>
/// Campo opcional de un PATCH: distingue «no vino» de «vino en null» (equivale a JsonNullable del backend anterior).
/// </summary>
[JsonConverter(typeof(OptionalConverterFactory))]
public readonly struct Optional<T>
{
    private readonly T? _value;
    public bool IsPresent { get; }
    public Optional(T? value) { _value = value; IsPresent = true; }
    public T? Value => _value;
    public static Optional<T> Undefined => default;
    public static implicit operator Optional<T>(T? value) => new(value);
}

public sealed class OptionalConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(Optional<>);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(
            typeof(OptionalConverter<>).MakeGenericType(typeToConvert.GetGenericArguments()[0]))!;

    private sealed class OptionalConverter<T> : JsonConverter<Optional<T>>
    {
        public override bool HandleNull => true;

        public override Optional<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            new(JsonSerializer.Deserialize<T>(ref reader, options));

        public override void Write(Utf8JsonWriter writer, Optional<T> value, JsonSerializerOptions options)
        {
            if (value.IsPresent) JsonSerializer.Serialize(writer, value.Value, options);
            else writer.WriteNullValue();
        }
    }
}

public static class JsonSetup
{
    public static void Configure(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.DictionaryKeyPolicy = null;
        options.PropertyNameCaseInsensitive = true;
        options.NumberHandling = JsonNumberHandling.AllowReadingFromString;
        // Texto con tildes tal cual (UTF-8), sin secuencias \uXXXX.
        options.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        options.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
        options.Converters.Add(new UtcDateTimeConverter());
    }

    public static readonly JsonSerializerOptions Options = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions();
        Configure(options);
        return options;
    }
}
