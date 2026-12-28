using CoffeeBreak.Domain.Model.DTO.Security.PrivilegesDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Tests.Support;

public record TestUser(Guid Id, string Email, ApiClient Api);

/// <summary>Base dos testes de integração. Cada teste cria os próprios dados, com nomes únicos.</summary>
[Collection(ApiCollection.Name)]
public abstract class ApiTest
{
    protected const string Password = "Usuario@Testes1";

    protected ApiTest(ApiFactory factory)
    {
        Factory = factory;
        Anonymous = factory.NewClient();
        Admin = factory.AdminSession.Clone();
    }

    protected ApiFactory Factory { get; }
    protected ApiClient Anonymous { get; }
    protected ApiClient Admin { get; }

    protected static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid().ToString("N")[..12]}";

    protected static Guid ResourceId(string url) => CoffeeBreak.Domain.Model.Seed.Menus.Resources.Single(r => r.Url == url).Id;

    protected static UserRequest UserData(string email, bool isAdmin = false, string? password = null, bool mustChange = false) => new()
    {
        FirstName = email.Split('@')[0],
        LastName = "Teste",
        Email = email,
        Position = "Teste",
        Password = password,
        IsAdmin = isAdmin,
        MustChangePassword = mustChange
    };

    /// <summary>Os dados de alteração do usuário, com a versão atual.</summary>
    protected async Task<UserRequest> Versioned(UserRequest request, Guid userId)
    {
        request.Version = await Admin.Version($"api/users/{userId}");
        return request;
    }

    protected Task<Guid> CreateUnit() => Admin.Create("api/units", new { name = Unique("unidade") });

    protected Task<Guid> CreateTeam(Guid unitId) => Admin.Create("api/teams", new { name = Unique("equipe"), unitId });

    protected Task<Guid> CreateRole() => Admin.Create("api/roles", new { name = Unique("perfil") });

    /// <summary>Login em um cliente novo, como outro navegador.</summary>
    protected async Task<ApiClient> SignIn(string email, string password)
    {
        var client = Factory.NewClient();
        await client.Login(email, password);
        return client;
    }

    /// <summary>Cria o usuário, vincula ao que for informado e faz o login.</summary>
    protected async Task<TestUser> CreateUser(Guid? unitId = null, Guid? teamId = null, Guid? roleId = null)
    {
        var email = $"{Unique("u")}@exemplo.com";
        var id = await Admin.Create("api/users", UserData(email, password: Password));
        if (unitId != null)
            await Admin.Create<object>("api/user-units", new { userId = id, unitId });
        if (teamId != null)
            await Admin.Create<object>("api/user-teams", new { userId = id, teamId = teamId });
        if (roleId != null)
            await Admin.Create<object>("api/user-roles", new { userId = id, roleId });

        return new TestUser(id, email, await SignIn(email, Password));
    }

    /// <summary>Concede as ações ao perfil e devolve os ids dos privilégios criados.</summary>
    protected async Task<List<Guid>> Grant(Guid roleId, string url, int scope, params int[] actions)
    {
        var ids = new List<Guid>();
        foreach (var action in actions)
            ids.Add(await Admin.Create("api/privileges", new PrivilegeRequest
            {
                RoleId = roleId,
                ResourceId = ResourceId(url),
                SecurityActionId = action,
                ScopeId = scope
            }));
        return ids;
    }
}
