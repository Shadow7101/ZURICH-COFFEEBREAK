using System.Threading.RateLimiting;
using CoffeeBreak.API.Middlewares;
using CoffeeBreak.API.Security;
using CoffeeBreak.API.Services;
using CoffeeBreak.Application;
using CoffeeBreak.Domain.Interfaces.Services.Security;
using CoffeeBreak.Domain.Model.More;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication(builder.Configuration);

// ---------- Sessão por cookie ----------
var session = builder.Configuration.GetSection(SessionSettings.SectionName).Get<SessionSettings>() ?? new SessionSettings();
if (session.IdleMinutes <= 0 || session.AbsoluteMinutes < session.IdleMinutes)
    throw new InvalidOperationException("Seção 'Session' inválida.");
builder.Services.AddSingleton(session);
builder.Services.AddSessionAuthentication();
builder.Services.AddHostedService<SessionCleanup>();

// ---------- Coffee Break ----------
builder.Services.AddHostedService<ExpiredOrdersCancellation>();
builder.Services.AddSingleton(builder.Configuration.GetSection(CoffeeBreakSettings.SectionName).Get<CoffeeBreakSettings>() ?? new CoffeeBreakSettings());

// ---------- E-mail ----------
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.SectionName));
if (!string.IsNullOrWhiteSpace(builder.Configuration[$"{SmtpOptions.SectionName}:Host"]))
    builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
else if (builder.Environment.IsDevelopment())
    builder.Services.AddScoped<IEmailSender, LogEmailSender>();
else
    throw new InvalidOperationException("Configure a seção 'Smtp' para enviar e-mails fora do ambiente de desenvolvimento.");

// ---------- Limite de tentativas por IP nos endpoints de autenticação ----------
var csrfLimit = builder.Configuration.GetValue<int?>("RateLimit:CsrfPermitLimit") ?? 30;
var authLimit = builder.Configuration.GetValue<int?>("RateLimit:AuthPermitLimit") ?? 10;
var resetLimit = builder.Configuration.GetValue<int?>("RateLimit:PasswordResetPermitLimit") ?? 5;
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    void PerIp(string policy, int limit, TimeSpan window) => options.AddPolicy(policy, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = window }));
    PerIp(RateLimits.Auth, authLimit, TimeSpan.FromMinutes(1));
    PerIp(RateLimits.Csrf, csrfLimit, TimeSpan.FromMinutes(1));
    PerIp(RateLimits.PasswordReset, resetLimit, TimeSpan.FromMinutes(15));
});

// ---------- CORS: somente para as origens configuradas, que também são as aceitas pela proteção CSRF ----------
const string CorsPolicy = "frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(CorsPolicy, policy => policy
    .WithOrigins(allowedOrigins)
    .WithMethods("GET", "POST", "PUT", "DELETE")
    .WithHeaders("Content-Type", CsrfMiddleware.HeaderName)
    .AllowCredentials()));

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi(options => options.AddSessionSecurity());

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();

    // Documentação interativa em /swagger.
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "CoffeeBreak API v1");
        options.UseRequestInterceptor(OpenApiSecurity.SwaggerCsrfInterceptor);
    });
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors(CorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<CsrfMiddleware>();
app.UseAuthorization();

app.MapControllers();

app.Run();
