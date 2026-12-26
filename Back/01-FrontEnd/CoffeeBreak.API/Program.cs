using System.Security.Cryptography;
using System.Threading.RateLimiting;
using CoffeeBreak.API.Middlewares;
using CoffeeBreak.API.Security;
using CoffeeBreak.API.Services;
using CoffeeBreak.Application;
using CoffeeBreak.Domain.Interfaces.Services.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication(builder.Configuration);

// ---------- JWT ----------
// Sem segredo configurado, o desenvolvimento usa um aleatório (as sessões caem ao reiniciar).
var developmentKey = builder.Environment.IsDevelopment() ? Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)) : null;
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .PostConfigure(options =>
    {
        if (string.IsNullOrEmpty(options.Key) && developmentKey != null)
            options.Key = developmentKey;
    })
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddJwtAuthentication();

// ---------- E-mail ----------
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.SectionName));
if (!string.IsNullOrWhiteSpace(builder.Configuration[$"{SmtpOptions.SectionName}:Host"]))
    builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
else if (builder.Environment.IsDevelopment())
    builder.Services.AddScoped<IEmailSender, LogEmailSender>();
else
    throw new InvalidOperationException("Configure a seção 'Smtp' para enviar e-mails fora do ambiente de desenvolvimento.");

// ---------- Limite de tentativas por IP nos endpoints de autenticação ----------
var authLimit = builder.Configuration.GetValue<int?>("RateLimit:AuthPermitLimit") ?? 10;
var resetLimit = builder.Configuration.GetValue<int?>("RateLimit:PasswordResetPermitLimit") ?? 5;
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    void PerIp(string policy, int limit, TimeSpan window) => options.AddPolicy(policy, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = window }));
    PerIp(RateLimits.Auth, authLimit, TimeSpan.FromMinutes(1));
    PerIp(RateLimits.PasswordReset, resetLimit, TimeSpan.FromMinutes(15));
});

// ---------- CORS: somente para as origens configuradas. A autenticação usa o cabeçalho, sem cookies ----------
const string CorsPolicy = "frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(CorsPolicy, policy => policy
    .WithOrigins(allowedOrigins)
    .WithMethods("GET", "POST", "PUT", "DELETE")
    .WithHeaders("Authorization", "Content-Type")));

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi(options => options.AddJwtSecurity());

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();

    // Documentação interativa em /swagger.
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "CoffeeBreak API v1"));
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors(CorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
