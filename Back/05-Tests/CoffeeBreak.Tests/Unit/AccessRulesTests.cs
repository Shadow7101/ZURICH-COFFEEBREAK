using CoffeeBreak.Persistence.Security;
using CoffeeBreak.Domain.Model.DTO.Security.Access;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Tests.Unit;

/// <summary>Regras puras, sem banco.</summary>
public class AccessRulesTests
{
    private static UserAccess Access(bool admin, params Grant[] grants) => new(Guid.NewGuid(), admin, grants);

    [Fact]
    public void Sem_privilegio_nao_ha_acesso()
        => Assert.Equal(ScopeIds.None, Access(false).ScopeFor(ResourceKeys.Users, SecurityActionIds.List));

    [Fact]
    public void Vale_o_maior_escopo_entre_os_perfis()
    {
        var access = Access(false, new Grant("/users", 1, ScopeIds.Own), new Grant("/USERS", 1, ScopeIds.Unit), new Grant("/users", 2, ScopeIds.Tenant));

        Assert.Equal(ScopeIds.Unit, access.ScopeFor(ResourceKeys.Users, SecurityActionIds.List));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(99)]
    public void Escopo_fora_do_catalogo_nao_concede_nada(int scope)
        => Assert.Equal(ScopeIds.None, Access(false, new Grant("/users", 1, scope)).ScopeFor("/users", 1));

    [Fact]
    public void Administrador_tem_acesso_total()
        => Assert.Equal(ScopeIds.Tenant, Access(true).ScopeFor("/qualquer", SecurityActionIds.Delete));

    [Fact]
    public void Covers_exige_escopo_igual_ou_maior()
    {
        var access = Access(false, new Grant("/users", 1, ScopeIds.Team));

        Assert.True(access.Covers([new Grant("/users", 1, ScopeIds.Own), new Grant("/users", 1, ScopeIds.Team)]));
        Assert.False(access.Covers([new Grant("/users", 1, ScopeIds.Unit)]));
        Assert.False(access.Covers([new Grant("/roles", 1, ScopeIds.Own)]));
    }

    [Theory]
    [InlineData("Valida@123", true)]
    [InlineData("curta@1A", true)]
    [InlineData("Cur@1a", false)]
    [InlineData("semmaiuscula@1", false)]
    [InlineData("SEMMINUSCULA@1", false)]
    [InlineData("SemNumero@", false)]
    [InlineData("SemEspecial1", false)]
    public void Politica_de_senha(string password, bool valid)
        => Assert.Equal(valid, new PasswordPolicyAttribute().IsValid(password));

    [Fact]
    public void Hash_de_senha_usa_salt_e_verifica()
    {
        var first = PasswordHasher.Hash("Valida@123");

        Assert.NotEqual(first, PasswordHasher.Hash("Valida@123"));
        Assert.True(PasswordHasher.Verify("Valida@123", first));
        Assert.False(PasswordHasher.Verify("Valida@124", first));
        Assert.False(PasswordHasher.Verify("qualquer", "!"));
    }
}
