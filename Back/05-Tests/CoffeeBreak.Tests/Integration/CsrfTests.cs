using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;
using CoffeeBreak.Domain.Model.DTO.Users.UserTokensDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Persistence;
using CoffeeBreak.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoffeeBreak.Tests.Integration;

/// <summary>Cenários TEST-CSRF da especificação (OWASP.md). O 020 depende do frontend.</summary>
public class CsrfTests(ApiFactory factory) : ApiTest(factory)
{
    private const string Units = "api/units";

    private object NewUnit() => new { name = Unique("unidade") };

    private static Action<HttpRequestMessage> Header(string name, string? value) => request =>
    {
        request.Headers.Remove(name);
        if (value != null)
            request.Headers.Add(name, value);
    };

    private static async Task Expect(HttpResponseMessage response, HttpStatusCode status, string? code = null)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(status == response.StatusCode, $"esperado {(int)status}, veio {(int)response.StatusCode}. {body}");
        if (code != null)
            Assert.Equal(code, JsonDocument.Parse(body).RootElement.GetProperty("code").GetString());
    }

    private async Task<HttpResponseMessage> Post(ApiClient api, Action<HttpRequestMessage>? configure = null)
        => await api.SendRaw(HttpMethod.Post, Units, NewUnit(), configure);

    [Fact] // 001 e 018
    public async Task Sem_token_csrf_responde_403()
        => await Expect(await Post(Admin, Header("X-CSRF-Token", null)), HttpStatusCode.Forbidden, "CSRF_TOKEN_MISSING");

    [Fact] // 002
    public async Task Token_csrf_invalido_responde_403()
        => await Expect(await Post(Admin, Header("X-CSRF-Token", "invalido")), HttpStatusCode.Forbidden, "CSRF_TOKEN_INVALID");

    [Fact] // 003
    public async Task Token_csrf_valido_prossegue()
        => await Expect(await Post(Admin), HttpStatusCode.Created);

    [Fact] // 004 e 016
    public async Task Token_de_outra_sessao_ou_usuario_responde_403()
    {
        var user = await CreateUser();

        await Expect(await Post(Admin, Header("X-CSRF-Token", user.Api.CsrfToken)), HttpStatusCode.Forbidden, "CSRF_TOKEN_INVALID");
    }

    [Fact] // 005
    public async Task Token_usado_apos_o_logout_e_recusado()
    {
        var user = await CreateUser();
        var copy = user.Api.Clone();
        await user.Api.Post("api/auth/logout", new { }, HttpStatusCode.NoContent);

        await Expect(await Post(copy), HttpStatusCode.Unauthorized, "SESSION_EXPIRED");
    }

    [Fact] // 006 e 012
    public async Task Login_cria_sessao_e_token_novos_e_invalida_os_anteriores()
    {
        var user = await CreateUser();
        var api = Factory.NewClient();
        await api.InitializeCsrf();
        var anonymous = api.Clone();

        var response = await api.Send(HttpMethod.Post, "api/auth/login", HttpStatusCode.OK,
            new LoginRequest { Email = user.Email, Password = Password });
        var cookie = response.Headers.GetValues("Set-Cookie").Single();
        var body = await response.Content.ReadAsStringAsync();
        await api.Read(response);

        Assert.NotEqual(anonymous.Cookie, api.Cookie);
        Assert.NotEqual(anonymous.CsrfToken, api.CsrfToken);
        Assert.StartsWith("__Host-session=", cookie);
        foreach (var attribute in new[] { "path=/", "secure", "httponly", "samesite=lax" })
            Assert.Contains(attribute, cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("domain=", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(api.Cookie!.Split('=')[1], body);
        await Expect(await Post(anonymous), HttpStatusCode.Unauthorized, "SESSION_EXPIRED");
        await Expect(await Post(api, Header("X-CSRF-Token", anonymous.CsrfToken)), HttpStatusCode.Forbidden, "CSRF_TOKEN_INVALID");
    }

    [Theory] // 007 e 015
    [InlineData("https://externo.example")]
    [InlineData("https://localhost.externo.example")]
    [InlineData("http://localhost")]
    [InlineData("null")]
    public async Task Origem_nao_autorizada_responde_403(string origin)
        => await Expect(await Post(Admin, Header("Origin", origin)), HttpStatusCode.Forbidden, "ORIGIN_NOT_ALLOWED");

    [Fact] // 008
    public async Task Requisicao_cross_site_responde_403()
        => await Expect(await Post(Admin, Header("Sec-Fetch-Site", "cross-site")), HttpStatusCode.Forbidden, "ORIGIN_NOT_ALLOWED");

    [Fact]
    public async Task Mesmo_site_exige_origem_da_lista()
    {
        Action<HttpRequestMessage> SameSite(string origin) => request =>
        {
            Header("Sec-Fetch-Site", "same-site")(request);
            Header("Origin", origin)(request);
        };

        await Expect(await Post(Admin, SameSite(ApiClient.Origin)), HttpStatusCode.Forbidden, "ORIGIN_NOT_ALLOWED");
        await Expect(await Post(Admin, SameSite("https://localhost:4200")), HttpStatusCode.Created);
    }

    [Fact] // 009
    public async Task Sem_origin_vale_o_referer_e_sem_os_dois_e_recusado()
    {
        await Expect(await Post(Admin, Header("Origin", null)), HttpStatusCode.Forbidden, "ORIGIN_NOT_ALLOWED");
        await Expect(await Post(Admin, request =>
        {
            Header("Origin", null)(request);
            Header("Referer", ApiClient.Origin + "/pagina")(request);
        }), HttpStatusCode.Created);
    }

    [Fact] // 010
    public async Task Get_nao_encerra_a_sessao()
    {
        await Admin.Get("api/auth/logout", HttpStatusCode.MethodNotAllowed);
        await Admin.Get("api/auth/me", HttpStatusCode.OK);
    }

    [Fact] // 011
    public async Task Login_exige_token_csrf()
    {
        var user = await CreateUser();
        var credentials = new LoginRequest { Email = user.Email, Password = Password };
        var api = Factory.NewClient();

        await Expect(await api.SendRaw(HttpMethod.Post, "api/auth/login", credentials), HttpStatusCode.Unauthorized, "SESSION_EXPIRED");
        await api.InitializeCsrf();
        await Expect(await api.SendRaw(HttpMethod.Post, "api/auth/login", credentials, Header("X-CSRF-Token", "invalido")),
            HttpStatusCode.Forbidden, "CSRF_TOKEN_INVALID");
    }

    [Fact] // 013 e 014
    public async Task Duas_abas_e_requisicoes_concorrentes_usam_o_mesmo_token()
    {
        var tab = Admin.Clone();
        await tab.InitializeCsrf();
        Assert.Equal(Admin.CsrfToken, tab.CsrfToken);

        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => Post(i % 2 == 0 ? Admin : tab)));

        Assert.All(responses, x => Assert.Equal(HttpStatusCode.Created, x.StatusCode));
    }

    [Fact] // 015
    public async Task Preflight_de_origem_externa_nao_e_liberado()
    {
        var response = await Anonymous.SendRaw(HttpMethod.Options, Units, configure: request =>
        {
            request.Headers.Add("Origin", "https://externo.example");
            request.Headers.Add("Access-Control-Request-Method", "POST");
        });

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact] // 017
    public async Task Logout_com_token_invalido_e_recusado()
    {
        var user = await CreateUser();

        await Expect(await user.Api.SendRaw(HttpMethod.Post, "api/auth/logout", configure: Header("X-CSRF-Token", "invalido")),
            HttpStatusCode.Forbidden, "CSRF_TOKEN_INVALID");
        await user.Api.Get("api/auth/me", HttpStatusCode.OK);
    }

    [Fact] // 019
    public async Task Token_sem_sessao_e_recusado()
    {
        var api = Admin.Clone();
        api.Cookie = null;

        await Expect(await Post(api), HttpStatusCode.Unauthorized, "SESSION_EXPIRED");
    }

    [Fact]
    public async Task Entrega_do_token_nao_tem_cache_e_recusa_outras_origens()
    {
        var response = await Anonymous.SendRaw(HttpMethod.Get, "api/security/csrf");

        Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.False(string.IsNullOrEmpty((await response.Content.ReadFromJsonAsync<CsrfResponse>())!.CsrfToken));
        await Expect(await Factory.NewClient().SendRaw(HttpMethod.Get, "api/security/csrf",
            configure: Header("Sec-Fetch-Site", "cross-site")), HttpStatusCode.Forbidden, "ORIGIN_NOT_ALLOWED");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Sessao_expira_por_inatividade_e_pelo_prazo_maximo(bool idle)
    {
        var user = await CreateUser();
        var past = DateTime.UtcNow.AddHours(-1);

        await Database(context =>
        {
            var sessions = context.UserTokens.Where(x => x.UserId == user.Id);
            return idle
                ? sessions.ExecuteUpdateAsync(s => s.SetProperty(x => x.LastUsedAt, past))
                : sessions.ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAt, past));
        });

        await user.Api.Get("api/auth/me", HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrador_revoga_uma_sessao()
    {
        var user = await CreateUser();
        var session = (await Admin.All<UserTokenShort>("api/user-tokens"))
            .Single(x => x.UserId == user.Id && x.Type == UserTokenType.Session);

        await Admin.Delete($"api/user-tokens/{session.Id}");

        await user.Api.Get("api/auth/me", HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Limpeza_apaga_somente_sessoes_anonimas_mortas()
    {
        var user = await CreateUser();
        await Factory.NewClient().InitializeCsrf();

        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IAuthRepository>()
            .DeleteDeadAnonymousSessions(DateTime.UtcNow.AddDays(1), CancellationToken.None);

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await context.UserTokens.AnyAsync(x => x.UserId == null));
        Assert.True(await context.UserTokens.AnyAsync(x => x.UserId == user.Id));
    }

    private async Task Database(Func<AppDbContext, Task> action)
    {
        using var scope = Factory.Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
