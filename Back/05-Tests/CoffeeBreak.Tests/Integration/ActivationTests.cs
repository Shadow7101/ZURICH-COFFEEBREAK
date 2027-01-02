using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using CoffeeBreak.Domain.Model.DTO.Location;
using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Tests.Support;

namespace CoffeeBreak.Tests.Integration;

/// <summary>Habilitar e desabilitar cadastros.</summary>
public class ActivationTests(ApiFactory factory) : ApiTest(factory)
{
    /// <summary>Como a listagem faz: relê o registro e grava só a situação.</summary>
    private static async Task SetActive(ApiClient api, string url, bool active, HttpStatusCode expected = HttpStatusCode.NoContent)
    {
        var record = JsonNode.Parse((await api.Get<JsonElement>(url)).GetRawText())!.AsObject();
        record["isActive"] = active;
        await api.Put(url, record, expected);
    }

    private async Task<bool> IsActive(string url) => (await Admin.Get<JsonElement>(url)).GetProperty("isActive").GetBoolean();

    [Fact]
    public async Task Unidade_e_equipe_desabilitam_e_gravar_sem_o_campo_mantem()
    {
        var unit = await CreateUnit();
        var team = await CreateTeam(unit);
        Assert.True(await IsActive($"api/units/{unit}"));

        await SetActive(Admin, $"api/units/{unit}", false);
        await SetActive(Admin, $"api/teams/{team}", false);
        await Admin.Put($"api/teams/{team}", new { name = Unique("equipe"), unitId = unit, version = await Admin.Version($"api/teams/{team}") });

        Assert.False(await IsActive($"api/units/{unit}"));
        Assert.False(await IsActive($"api/teams/{team}"));
    }

    [Fact]
    public async Task Perfil_desabilitado_nao_concede_e_o_de_sistema_nao_desabilita()
    {
        var role = await CreateRole();
        await Grant(role, "/units", ScopeIds.Tenant, SecurityActionIds.List);
        var user = await CreateUser(roleId: role);
        await user.Api.Get("api/units", HttpStatusCode.OK);

        await SetActive(Admin, $"api/roles/{role}", false);
        await user.Api.Get("api/units", HttpStatusCode.Forbidden);
        await SetActive(Admin, $"api/roles/{role}", true);
        await user.Api.Get("api/units", HttpStatusCode.OK);

        await SetActive(Admin, $"api/roles/{ProtectedAccounts.AdministratorRoleId}", false, HttpStatusCode.BadRequest);
        await SetActive(Admin, $"api/roles/{ProtectedAccounts.FacilitiesRoleId}", false, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("/modules")]
    [InlineData("/resources")]
    public async Task Cadastros_de_modulos_e_recursos_nao_desabilitam(string url)
    {
        var resource = ResourceId(url);
        var module = CoffeeBreak.Domain.Model.Seed.Menus.Resources.Single(x => x.Id == resource).ModuleId;

        await SetActive(Admin, $"api/resources/{resource}", false, HttpStatusCode.BadRequest);
        await SetActive(Admin, $"api/modules/{module}", false, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Pais_e_estado_desabilitados_sao_informados_nas_listas()
    {
        var country = 991; // código fora do seed e dos outros testes
        var state = 99;
        await Admin.Post("api/countries", new { id = country, name = Unique("pais"), code = "ZZ" }, HttpStatusCode.Created);
        await Admin.Post("api/states", new { id = state, name = Unique("uf"), code = "ZY", countryId = country }, HttpStatusCode.Created);
        async Task<bool> State() => (await Admin.Get<List<StateItem>>($"api/lookups/states?countryId={country}")).Single().IsActive;
        Assert.True(await State());

        await SetActive(Admin, $"api/countries/{country}", false);

        Assert.False((await Admin.Get<List<CountryItem>>("api/lookups/countries")).Single(x => x.Id == country).IsActive);
        Assert.False(await State()); // o estado de um país desabilitado também não é oferecido
    }
}
