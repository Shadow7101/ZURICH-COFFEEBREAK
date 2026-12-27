using CoffeeBreak.Domain.Model.DTO.Location;
using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Domain.Model.Seed;
using CoffeeBreak.Tests.Support;
using System.Net;

namespace CoffeeBreak.Tests.Integration;

public class LocationTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Cadastra_altera_e_exclui_pais_e_estado()
    {
        await Admin.Create<int>("api/countries", new { id = 858, name = "Uruguai", code = "uy" });
        await Admin.Create<int>("api/states", new { id = 8001, name = "Montevidéu", code = "mo", countryId = 858 });

        await Admin.Put("api/states/8001", new { name = "Canelones", code = "CA", countryId = 858 });
        var state = await Admin.Get<StateResponse>("api/states/8001");
        Assert.Equal(("Canelones", "CA", "Uruguai"), (state.Name, state.Code, state.CountryName));

        await Admin.Delete("api/countries/858", HttpStatusCode.BadRequest); // tem estado
        await Admin.Delete("api/states/8001");
        await Admin.Delete("api/countries/858");
        await Admin.Get("api/countries/858", HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Recusa_repetidos_e_o_que_esta_em_uso()
    {
        await Admin.Post("api/countries", new { id = Locations.BrazilId, name = "Outro", code = "XX" }, HttpStatusCode.BadRequest);
        await Admin.Post("api/countries", new { id = 901, name = "Outro", code = "BR" }, HttpStatusCode.BadRequest);
        await Admin.Post("api/states", new { id = 9001, name = "Outro", code = "PR", countryId = Locations.BrazilId }, HttpStatusCode.BadRequest);

        var unit = await Admin.Create("api/units", new { name = Unique("unidade"), stateId = 23 });
        await Admin.Delete("api/states/23", HttpStatusCode.BadRequest);
        await Admin.Delete($"api/units/{unit}");
        // A unidade excluída não prende o estado. O 23 é do seed: recriado em seguida para os outros testes.
        await Admin.Delete("api/states/23");
        await Admin.Create<int>("api/states", new { id = 23, name = "Ceará", code = "CE", countryId = Locations.BrazilId });
    }

    [Fact]
    public async Task Gravar_exige_o_escopo_de_todos_os_registros()
    {
        var role = await CreateRole();
        await Grant(role, ResourceKeys.Countries, ScopeIds.Unit, SecurityActionIds.List, SecurityActionIds.Create);
        var user = await CreateUser(roleId: role);

        await user.Api.Get("api/countries", HttpStatusCode.OK);
        await user.Api.Post("api/countries", new { id = 902, name = "Sem acesso", code = "SA" }, HttpStatusCode.Forbidden);
    }
}
