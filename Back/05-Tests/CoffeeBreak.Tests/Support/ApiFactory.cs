using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using CoffeeBreak.Persistence;
using CoffeeBreak.Domain.Interfaces.Services.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CoffeeBreak.Tests.Support;

/// <summary>Guarda os e-mails em memória para os testes lerem o código de recuperação.</summary>
public sealed class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<(string To, string Body)> _sent = new();

    public Task Send(string to, string subject, string body, CancellationToken cancellationToken)
    {
        _sent.Enqueue((to, body));
        return Task.CompletedTask;
    }

    public int CountFor(string email) => _sent.Count(x => x.To == email);

    public string LastCodeFor(string email)
        => Regex.Match(_sent.Last(x => x.To == email).Body, @"senha é: (\d{6})").Groups[1].Value;
}

/// <summary>
/// Sobe a API em memória com um banco exclusivo, criado pelas migrations e apagado no final.
/// O servidor SQL padrão é o LocalDB; outro pode ser informado em COFFEEBREAK_TEST_SERVER.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string DatabasePrefix = "CoffeeBreakTests_";

    public const string AdminPassword = "Admin@Testes1";

    private readonly string _connectionString =
        $"Server={Environment.GetEnvironmentVariable("COFFEEBREAK_TEST_SERVER") ?? @"(localdb)\MSSQLLocalDB"};" +
        $"Database={DatabasePrefix}{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True";

    public FakeEmailSender Emails { get; } = new();

    /// <summary>Sessão do Admin, aberta uma vez para toda a execução.</summary>
    public ApiClient AdminSession { get; private set; } = null!;

    public ApiClient NewClient() => new(CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri(ApiClient.Origin), // o cookie de sessão é Secure
        HandleCookies = false,
        AllowAutoRedirect = false
    }));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
        builder.UseSetting("RateLimit:AuthPermitLimit", "100000");
        builder.UseSetting("RateLimit:PasswordResetPermitLimit", "100000");
        builder.UseSetting("RateLimit:CsrfPermitLimit", "100000");
        builder.UseSetting("Cors:AllowedOrigins:0", "https://localhost:4200");
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureTestServices(services => services.AddSingleton<IEmailSender>(Emails));
    }

    public async Task InitializeAsync()
    {
        using (var scope = Services.CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;
            EnsureIsTestDatabase(database);
            await database.MigrateAsync();
        }

        // A senha do Admin do seed é desconhecida: os testes a redefinem pela recuperação de senha.
        var client = NewClient();
        await client.ResetPassword(this, ProtectedAccounts.AdminEmail, AdminPassword);
        await client.Login(ProtectedAccounts.AdminEmail, AdminPassword);
        AdminSession = client;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        using (var scope = Services.CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;
            EnsureIsTestDatabase(database);
            await database.EnsureDeletedAsync();
        }
        await DisposeAsync();
    }

    /// <summary>Trava de segurança: nunca migrar nem apagar o banco da configuração da aplicação.</summary>
    private static void EnsureIsTestDatabase(DatabaseFacade database)
    {
        var name = database.GetDbConnection().Database;
        if (!name.StartsWith(DatabasePrefix, StringComparison.Ordinal))
            throw new InvalidOperationException($"Os testes apontaram para o banco '{name}'. Execução interrompida.");
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
