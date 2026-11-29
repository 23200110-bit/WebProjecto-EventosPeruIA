using System.Threading.RateLimiting;
using EventosPeruIA.CORE.Core.DTOs;
using EventosPeruIA.CORE.Core.Interfaces;
using EventosPeruIA.CORE.Core.Interfaces.Repositories;
using EventosPeruIA.CORE.Core.Interfaces.Services;
using EventosPeruIA.CORE.Core.Services;
using EventosPeruIA.CORE.Infrastructure.Data;
using EventosPeruIA.CORE.Infrastructure.Repositories;
using EventosPeruIA.CORE.Infrastructure.Shared;
using EventosPeruIA.API.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment()) {
    builder.Configuration["PasswordReset:DeliveryMode"] ??= "Local";
    builder.Configuration["PasswordReset:PublicResetUrl"] ??= "http://localhost:5279/recuperar-contrasena";
}
var _config = builder.Configuration;
var cnx = _config.GetConnectionString("DevConnection");

if (string.IsNullOrWhiteSpace(cnx))
	throw new InvalidOperationException("Configura ConnectionStrings__DevConnection como variable de entorno o ConnectionStrings:DevConnection con user-secrets; no guardes contraseñas en appsettings.json.");

builder.Services.AddDbContext<PostgresContext>(options =>
	options.UseNpgsql(cnx));

builder.Services.AddScoped<IUserProfileRepository, UserProfileRepository>();
builder.Services.AddScoped<IRecommendationRepository, RecommendationRepository>();
builder.Services.AddScoped<IEventReviewRepository, EventReviewRepository>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();
builder.Services.AddScoped<IEventReviewService, EventReviewService>();
builder.Services.AddScoped<IEventoRepository, EventoRepository>();
builder.Services.AddScoped<IEventoService, EventoService>();

builder.Services.AddScoped<IPersonalRepository, PersonalRepository>();
builder.Services.AddScoped<IPersonalService, PersonalService>();
builder.Services.AddScoped<IEventCatalogRepository, EventCatalogRepository>();
builder.Services.AddScoped<IEventCatalogService, EventCatalogService>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IReporteRepository, ReporteRepository>();
builder.Services.AddScoped<IReporteService, ReporteService>();
builder.Services.AddSingleton<ReporteOrganizadorCache>();
// Inyección de dependencias para el módulo de Entradas
builder.Services.AddScoped<IEntradaRepository, EntradaRepository>();
builder.Services.AddScoped<IEntradaService, EntradaService>();

// Registros de Santiago (US-012)
builder.Services.AddScoped<ICheckInRepository, CheckInRepository>();
builder.Services.AddScoped<ICheckInService, CheckInService>();

builder.Services.AddSharedInfrastructure(_config);
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IAsistentesRepository, AsistentesRepository>();
builder.Services.AddScoped<IAsistentesService, AsistentesService>();
builder.Services.AddScoped<IAiRepository, AiRepository>();
builder.Services.AddScoped<IAiService, AiService>();
builder.Services.AddScoped<IEmbeddingService, EmbeddingService>();
builder.Services.AddScoped<IRagChatService, RagChatService>();
builder.Services.AddScoped<SystemBugReportService>();
builder.Services.AddScoped<SystemBugIncidentProcessor>();
builder.Services.AddHostedService<EmbeddingQueueWorker>();
builder.Services.AddHostedService<SystemBugIncidentWorker>();
builder.Services.AddHttpClient<AdminAgentService>(client => client.Timeout = TimeSpan.FromMinutes(2));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IPurchaseRepository, PurchaseRepository>();
builder.Services.AddScoped<IPurchaseService, PurchaseService>();
builder.Services.AddScoped<IPasswordResetRepository, PasswordResetRepository>();
builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();
builder.Services.AddTransient<IPasswordResetMail>(services => {
    var config=services.GetRequiredService<IConfiguration>();
    var mode=config["PasswordReset:DeliveryMode"]??"Smtp";
    return mode.Equals("Local",StringComparison.OrdinalIgnoreCase)
        ? ActivatorUtilities.CreateInstance<LocalPasswordResetMail>(services)
        : ActivatorUtilities.CreateInstance<SmtpPasswordResetMail>(services);
});
builder.Services.AddTransient<IEmailSender>(services => {
    var config=services.GetRequiredService<IConfiguration>();
    var mode=config["Email:DeliveryMode"]??config["PasswordReset:DeliveryMode"]??"Local";
    return mode.Equals("Smtp",StringComparison.OrdinalIgnoreCase)
        ? ActivatorUtilities.CreateInstance<SmtpEmailSender>(services)
        : ActivatorUtilities.CreateInstance<LocalEmailSender>(services);
});
builder.Services.AddScoped<ITicketMailService, TicketMailService>();
builder.Services.AddScoped<IAvisoEventoService, AvisoEventoService>();
builder.Services.AddHttpClient<IGoogleTokenValidator, GoogleTokenValidator>(client => client.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddScoped<IGoogleAuthService, GoogleAuthService>();
builder.Services.AddHttpClient<IFlyerExtractor, GeminiFlyerExtractor>(client => client.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddHttpClient<IModeloIA, GeminiModeloIA>(client => client.Timeout = TimeSpan.FromMinutes(2));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("password-reset", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit=5, Window=TimeSpan.FromMinutes(15), QueueLimit=0 }));
    options.AddPolicy("register", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit=10, Window=TimeSpan.FromHours(1), QueueLimit=0 }));
    options.AddPolicy("chat", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirst("UserId")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddAuthorization();
builder.Services.AddControllers();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.MapOpenApi();
}

app.Use(async (context, next) =>
{
    try { await next(context); }
    catch (ProyectoException exception)
    {
        context.Response.StatusCode = exception.Status;
        await context.Response.WriteAsJsonAsync(new { mensaje = exception.Message });
    }
    catch (Npgsql.PostgresException exception) when (context.Request.Path.StartsWithSegments("/api/admin") && exception.SqlState is "P0001" or "23514")
    {
        context.Response.StatusCode = 409;
        await context.Response.WriteAsJsonAsync(new { mensaje = "La acción no es válida para el estado actual del registro." });
    }
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapGet("/health", HealthCheck);

app.Run();

static async Task<IResult> HealthCheck(PostgresContext db, CancellationToken ct)
{
    try
    {
        if (await db.Database.CanConnectAsync(ct))
            return Results.Ok(new { status = "ok" });
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
    catch (Npgsql.NpgsqlException)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
}

public partial class Program { }
