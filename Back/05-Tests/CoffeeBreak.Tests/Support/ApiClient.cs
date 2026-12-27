using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;

namespace CoffeeBreak.Tests.Support;

/// <summary>
/// Chamadas HTTP com o status esperado conferido; a falha mostra o corpo da resposta.
/// Comporta-se como o navegador: guarda o cookie de sessão, envia a origem e o token CSRF.
/// </summary>
public sealed class ApiClient(HttpClient http)
{
    public const string Origin = "https://localhost";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>O cookie de sessão, no formato "nome=valor".</summary>
    public string? Cookie { get; set; }
    public string? CsrfToken { get; set; }

    /// <summary>Outra aba: mesma sessão e mesmo token, no estado atual.</summary>
    public ApiClient Clone() => new(http) { Cookie = Cookie, CsrfToken = CsrfToken };

    public async Task InitializeCsrf()
        => CsrfToken = (await Get<CsrfResponse>("api/security/csrf")).CsrfToken;

    /// <summary>Envia sem conferir o status. <paramref name="configure"/> altera os cabeçalhos para os testes de segurança.</summary>
    public async Task<HttpResponseMessage> SendRaw(HttpMethod method, string url, object? body = null,
        Action<HttpRequestMessage>? configure = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body != null)
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        if (Cookie != null)
            request.Headers.Add("Cookie", Cookie);
        if (method != HttpMethod.Get && method != HttpMethod.Options)
        {
            request.Headers.Add("Origin", Origin);
            request.Headers.Add("Sec-Fetch-Site", "same-origin");
            if (CsrfToken != null)
                request.Headers.Add("X-CSRF-Token", CsrfToken);
        }
        configure?.Invoke(request);

        var response = await http.SendAsync(request);
        if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            var cookie = cookies.Single().Split(';')[0];
            if (cookie.EndsWith('='))
                (Cookie, CsrfToken) = (null, null);
            else
                Cookie = cookie;
        }
        return response;
    }

    public async Task<HttpResponseMessage> Send(HttpMethod method, string url, HttpStatusCode expected, object? body = null)
    {
        if (method != HttpMethod.Get && CsrfToken == null)
            await InitializeCsrf();

        var response = await SendRaw(method, url, body);
        if (response.StatusCode != expected)
            Assert.Fail($"{method} {url}: esperado {(int)expected}, veio {(int)response.StatusCode}. {await response.Content.ReadAsStringAsync()}");
        return response;
    }

    public async Task<T> Get<T>(string url)
        => (await (await Send(HttpMethod.Get, url, HttpStatusCode.OK)).Content.ReadFromJsonAsync<T>(Json))!;

    public Task Get(string url, HttpStatusCode expected) => Send(HttpMethod.Get, url, expected);
    public Task Post(string url, object body, HttpStatusCode expected) => Send(HttpMethod.Post, url, expected, body);
    public Task Put(string url, object body, HttpStatusCode expected = HttpStatusCode.NoContent) => Send(HttpMethod.Put, url, expected, body);
    public Task Delete(string url, HttpStatusCode expected = HttpStatusCode.NoContent) => Send(HttpMethod.Delete, url, expected);

    /// <summary>A versão atual do registro, para a alteração.</summary>
    public async Task<byte[]> Version(string url)
        => (await Get<JsonElement>(url)).GetProperty("version").GetBytesFromBase64();

    /// <summary>Percorre todas as páginas de uma listagem.</summary>
    public async Task<List<T>> All<T>(string url)
    {
        var items = new List<T>();
        for (var page = 1; ; page++)
        {
            var result = await Get<PagedResult<T>>($"{url}?pageSize={PageRequest.MaxPageSize}&page={page}");
            items.AddRange(result.Items);
            if (page >= result.TotalPages)
                return items;
        }
    }

    /// <summary>Inclui e devolve o id gerado.</summary>
    public async Task<T> Create<T>(string url, object body)
    {
        var response = await Send(HttpMethod.Post, url, HttpStatusCode.Created, body);
        var content = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        return content.GetProperty("id").Deserialize<T>(Json)!;
    }

    public Task<Guid> Create(string url, object body) => Create<Guid>(url, body);

    /// <summary>Login nesta "aba": a sessão e o token passam a ser os novos.</summary>
    public async Task<AuthResponse> Login(string email, string password)
        => await Read(await Send(HttpMethod.Post, "api/auth/login", HttpStatusCode.OK, new LoginRequest { Email = email, Password = password }));

    public async Task<AuthResponse> Read(HttpResponseMessage response)
    {
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        CsrfToken = auth.CsrfToken;
        return auth;
    }

    public async Task ResetPassword(ApiFactory factory, string email, string newPassword)
    {
        await Post("api/auth/forgot-password", new { email }, HttpStatusCode.Accepted);
        await Post("api/auth/reset-password", new { email, code = factory.Emails.LastCodeFor(email), newPassword }, HttpStatusCode.NoContent);
    }
}
