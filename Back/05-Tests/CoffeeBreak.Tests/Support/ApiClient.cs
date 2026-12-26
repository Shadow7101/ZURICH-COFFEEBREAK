using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;

namespace CoffeeBreak.Tests.Support;

/// <summary>Chamadas HTTP com o status esperado conferido; a falha mostra o corpo da resposta.</summary>
public sealed class ApiClient(HttpClient http, string? token = null)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public ApiClient WithToken(string newToken) => new(http, newToken);

    public async Task<HttpResponseMessage> Send(HttpMethod method, string url, HttpStatusCode expected, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body != null)
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        if (token != null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await http.SendAsync(request);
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

    public async Task<AuthResponse> Login(string email, string password)
        => await Read(await Send(HttpMethod.Post, "api/auth/login", HttpStatusCode.OK, new LoginRequest { Email = email, Password = password }));

    public async Task<AuthResponse> Read(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!;

    public async Task ResetPassword(ApiFactory factory, string email, string newPassword)
    {
        await Post("api/auth/forgot-password", new { email }, HttpStatusCode.Accepted);
        await Post("api/auth/reset-password", new { email, code = factory.Emails.LastCodeFor(email), newPassword }, HttpStatusCode.NoContent);
    }
}
