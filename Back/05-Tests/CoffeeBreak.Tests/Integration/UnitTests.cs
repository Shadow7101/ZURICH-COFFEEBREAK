using CoffeeBreak.Domain.Model.DTO.Security.UnitsDTO;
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
            new { name = Unique("unidade"), code, city = " Curitiba ", state = "pr", managerId = manager.Id });

        var unit = await Admin.Get<UnitResponse>($"api/units/{id}");

        Assert.Equal((code, "Curitiba", "PR", manager.Id), (unit.Code, unit.City, unit.State, unit.ManagerId));
        Assert.False(string.IsNullOrWhiteSpace(unit.ManagerName));
        Assert.Contains(await Admin.All<UnitShort>("api/units"), x => x.Id == id && x.Code == code && x.ManagerName == unit.ManagerName);
    }

    [Fact]
    public async Task Recusa_codigo_repetido_estado_invalido_e_responsavel_inexistente()
    {
        var code = Guid.NewGuid().ToString("N")[..12];
        await Admin.Create("api/units", new { name = Unique("unidade"), code });

        await Admin.Post("api/units", new { name = Unique("unidade"), code }, HttpStatusCode.BadRequest);
        await Admin.Post("api/units", new { name = Unique("unidade"), state = "Paraná" }, HttpStatusCode.BadRequest);
        await Admin.Post("api/units", new { name = Unique("unidade"), managerId = Guid.NewGuid() }, HttpStatusCode.BadRequest);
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
