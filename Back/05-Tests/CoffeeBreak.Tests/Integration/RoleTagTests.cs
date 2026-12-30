using System.Net;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Users.RoleTagsDTO;
using CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;
using CoffeeBreak.Tests.Support;

namespace CoffeeBreak.Tests.Integration;

public class RoleTagTests(ApiFactory factory) : ApiTest(factory)
{
    private Task<Guid> CreateTag(string name) => Admin.Create("api/role-tags", new { name, color = "success" });

    private async Task<IEnumerable<Guid>> RolesWith(params Guid[] chips)
        => (await Admin.Get<PagedResult<RoleShort>>($"api/roles?pageSize=100&{string.Join('&', chips.Select(x => $"roleTagId={x}"))}"))
            .Items.Select(x => x.Id);

    [Fact]
    public async Task O_perfil_recebe_e_perde_tags_e_a_lista_filtra_por_eles()
    {
        var first = await CreateTag(Unique("tema"));
        var second = await CreateTag(Unique("tema"));
        var name = Unique("perfil");
        var roleId = await Admin.Create("api/roles", new { name, roleTagIds = new[] { first } });
        var otherId = await Admin.Create("api/roles", new { name = Unique("perfil"), roleTagIds = new[] { second } });

        Assert.Equal([roleId], await RolesWith(first));
        Assert.Equal(new[] { roleId, otherId }.Order(), (await RolesWith(first, second)).Order());

        // Sem o campo, as tags são mantidas.
        var role = await Admin.Get<RoleResponse>($"api/roles/{roleId}");
        await Admin.Put($"api/roles/{roleId}", new { name, version = role.Version });
        role = await Admin.Get<RoleResponse>($"api/roles/{roleId}");
        var tag = Assert.Single(role.Tags);
        Assert.Equal((first, "success"), (tag.Id, tag.Color));

        await Admin.Put($"api/roles/{roleId}", new { name, roleTagIds = Array.Empty<Guid>(), version = role.Version });
        Assert.Empty((await Admin.Get<RoleResponse>($"api/roles/{roleId}")).Tags);
        Assert.Empty(await RolesWith(first));
    }

    [Fact]
    public Task A_cor_da_tag_precisa_ser_uma_das_previstas()
        => Admin.Post("api/role-tags", new { name = Unique("tema"), color = "rosa" }, HttpStatusCode.BadRequest);

    [Fact]
    public async Task Excluir_a_tag_a_retira_dos_perfis_e_libera_o_nome()
    {
        var name = Unique("tema");
        var tagId = await CreateTag(name);
        var roleId = await Admin.Create("api/roles", new { name = Unique("perfil"), roleTagIds = new[] { tagId } });
        Assert.Single((await Admin.Get<RoleResponse>($"api/roles/{roleId}")).Tags);

        await Admin.Delete($"api/role-tags/{tagId}");

        Assert.Empty((await Admin.Get<RoleResponse>($"api/roles/{roleId}")).Tags);
        Assert.Empty((await Admin.Get<PagedResult<RoleTagShort>>($"api/role-tags?search={Uri.EscapeDataString(name)}")).Items);
        await CreateTag(name);
    }
}
