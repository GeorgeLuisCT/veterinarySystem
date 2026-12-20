using VetSaas.Shared.Infrastructure.Http;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using VetSaas;
using VetSaas.Modules.Platform;
using VetSaas.Modules.Platform.Application;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure;
using VetSaas.Shared.Infrastructure.Json;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Tenancy;
using VetSaas.Shared.Infrastructure.Time;
using VetSaas.Shared.Middlewares;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

string connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Falta la cadena de conexión (ConnectionStrings:Default).");

// ---- Persistencia: un contexto de plataforma y uno de negocio que apunta al schema de la empresa de la petición ----
builder.Services.AddDbContext<PlatformDbContext>(options => PersistenceSetup.ConfigurePlatform(options, connectionString));
builder.Services.AddDbContext<TenantDbContext>(options => PersistenceSetup.ConfigureTenant(options, connectionString));

// ---- Multi-tenant por schema ----
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddSingleton<ITenantRegistry, TenantRegistry>();
builder.Services.AddSingleton<ITenantResolver, TenantResolver>();
builder.Services.AddSingleton<ITenantProvisioner, TenantProvisioner>();
builder.Services.AddMemoryCache();

// ---- Seguridad ----
var jwtOptions = new JwtOptions
{
    Secret = builder.Configuration["Jwt:Secret"] ?? "",
    AccessTokenMinutes = builder.Configuration.GetValue("Jwt:AccessTokenMinutes", 15),
    RefreshTokenDays = builder.Configuration.GetValue("Jwt:RefreshTokenDays", 30),
};
builder.Services.AddSingleton(jwtOptions);
builder.Services.AddSingleton<IJwtService, JwtService>();
builder.Services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IClock, SystemClock>();
// «Hoy» de la clínica en la zona de cada sucursal (ADR 0003 §5).
builder.Services.AddScoped<IBranchTimeZoneSource, DbBranchTimeZoneSource>();
builder.Services.AddScoped<IBranchClock, BranchClock>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IBranchScope, BranchScope>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Los claims se leen con su nombre original (userId, roles, tenant…), sin el renombrado de .NET.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwtOptions.SigningKey(),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "sub",
            RoleClaimType = AppClaims.Roles,
        };
    });

builder.Services.AddAuthorization(options =>
{
    // Panel de plataforma: solo tokens con el claim is_superadmin=true.
    options.AddPolicy(PlatformEndpoints.SuperAdminPolicy, policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim(AppClaims.IsSuperAdmin, "true"));

    // Acciones exclusivas de dueños de plataforma (equipo, suspender/reactivar empresas, etc.).
    options.AddPolicy(PlatformEndpoints.PlatformOwnerPolicy, policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim(AppClaims.IsSuperAdmin, "true")
        .RequireClaim(AppClaims.PlatformRole, nameof(PlatformRole.OWNER)));
});
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, PlatformAuthorizationResultHandler>();

// Detrás de nginx la IP real y el esquema llegan en X-Forwarded-*.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = builder.Configuration.GetValue("Proxy:ForwardLimit", 1);
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

string[] corsOrigins = (builder.Configuration["Cors:Origins"] ?? "http://localhost:3000")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
// En producción cada frontend llama a /api de su mismo host (ADR 0002), así que CORS solo hace falta en desarrollo.
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(corsOrigins)
    .AllowAnyHeader()
    .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS", "PATCH")
    .AllowCredentials()));

builder.Services.ConfigureHttpJsonOptions(options => JsonSetup.Configure(options.SerializerOptions));
// JSON roto o tipos mal formados lanzan BadHttpRequestException en todos los entornos: el middleware responde 400 BAD_INPUT
// con el cuerpo único en vez de un 400 vacío.
builder.Services.Configure<Microsoft.AspNetCore.Routing.RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.AddValidatorsFromAssemblyContaining<Program>(includeInternalTypes: true);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.CustomSchemaIds(type => type.FullName?.Replace('+', '.')));

builder.Services.AddModules();

var app = builder.Build();

app.UseForwardedHeaders();
// Errores sin excepción (401/403 del esquema JWT, 405, 415…) también salen con el cuerpo único.
app.UseErrorBodiesForEmptyResponses();
app.UseMiddleware<ExceptionMiddleware>();
app.UseCors();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseMiddleware<TenantMiddleware>();
app.UseAuthorization();
app.UseMiddleware<FeatureGateMiddleware>();

app.MapHealthEndpoints();
app.MapModules();

// Una ruta de la API que no existe responde con el mismo formato de error que el resto; si tiene la forma de una ruta con id
// pero el id no es un UUID, 400 BAD_INPUT con el campo (MalformedIdRoutes).
MalformedIdRoutes? malformedIds = null;
app.MapFallback("/api/{**path}", (HttpContext context) =>
{
    malformedIds?.ThrowIfMalformed(context.Request);
    throw new NotFoundException("Recurso no encontrado");
});

// La API no arranca si un endpoint queda sin clasificar en EndpointAccessMap, si una regla de FeatureGateMap no cubre ninguna ruta
// si un endpoint recibe una sucursal sin pasar por IBranchScope (BranchScopeGuard) o si un id queda sin clasificar en BranchRecords
// (BranchRecordGuard).
IEnumerable<Endpoint> registered = ((IEndpointRouteBuilder)app).DataSources.SelectMany(ds => ds.Endpoints).ToList();
malformedIds = new MalformedIdRoutes(registered);
EndpointAccessGuard.Verify(registered);
FeatureGateGuard.Verify(registered);
BranchScopeGuard.Verify(registered);
BranchRecordGuard.Verify(registered);

// Al arrancar: migraciones de la plataforma y del schema de cada empresa, y datos iniciales.
if (!args.Contains("--no-migrate"))
{
    await app.Services.GetRequiredService<ITenantProvisioner>().MigrateAllAsync();
    await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<IPlatformService>().BootstrapAsync();
}

app.Run();

public partial class Program { }
