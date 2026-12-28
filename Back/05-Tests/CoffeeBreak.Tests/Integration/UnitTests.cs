using CoffeeBreak.Domain.Model.DTO.Location;
using CoffeeBreak.Domain.Model.DTO.Security.UnitsDTO;
using CoffeeBreak.Domain.Model.Seed;
using CoffeeBreak.Tests.Support;
using System.Net;

namespace CoffeeBreak.Tests.Integration;

public class UnitTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Grava_codigo_cidade_estado_e_responsavel()
    {
        var manager = await CreateUser();
        var code = Unique("c");
        var id = await Admin.Create("api/units",
            new { name = Unique("unidade"), code, city = " Curitiba ", stateId = 41, managerId = manager.Id });

        var unit = await Admin.Get<UnitResponse>($"api/units/{id}");

        Assert.Equal((code, "Curitiba", manager.Id), (unit.Code, unit.City, unit.ManagerId));
        // O país vem do estado quando não é informado.
        Assert.Equal((Locations.BrazilId, "Brasil", 41, "PR", "Paraná"),
            (unit.CountryId, unit.CountryName, unit.StateId, unit.StateCode, unit.StateName));
        Assert.False(string.IsNullOrWhiteSpace(unit.ManagerName));
        Assert.Contains(await Admin.All<UnitShort>("api/units"), x => x.Id == id && x.Code == code && x.ManagerName == unit.ManagerName);
    }

    [Fact]
    public async Task Recusa_codigo_repetido_local_invalido_e_responsavel_inexistente()
    {
        var code = Guid.NewGuid().ToString("N")[..12];
        await Admin.Create("api/units", new { name = Unique("unidade"), code });

        await Admin.Post("api/units", new { name = Unique("unidade"), code }, HttpStatusCode.BadRequest);
        await Admin.Post("api/units", new { name = Unique("unidade"), stateId = 999 }, HttpStatusCode.BadRequest);
        await Admin.Post("api/units", new { name = Unique("unidade"), countryId = 999 }, HttpStatusCode.BadRequest);
        await Admin.Post("api/units", new { name = Unique("unidade"), countryId = 999, stateId = 41 }, HttpStatusCode.BadRequest);
        await Admin.Post("api/units", new { name = Unique("unidade"), managerId = Guid.NewGuid() }, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Paises_e_estados_sao_consultados_por_usuario_autenticado()
    {
        var user = await CreateUser();

        var country = Assert.Single(await user.Api.Get<List<CountryItem>>("api/lookups/countries"));
        Assert.Equal(27, (await user.Api.Get<List<StateItem>>($"api/lookups/states?countryId={country.Id}")).Count);
        Assert.Empty(await user.Api.Get<List<StateItem>>("api/lookups/states?countryId=999"));
        await Anonymous.Get("api/lookups/states", HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Excluir_o_responsavel_deixa_a_unidade_sem_responsavel()
    {
        var manager = await CreateUser();
        var id = await Admin.Create("api/units", new { name = Unique("unidade"), managerId = manager.Id });

        await Admin.Delete($"api/users/{manager.Id}");

        Assert.Null((await Admin.Get<UnitResponse>($"api/units/{id}")).ManagerId);
    }
}
