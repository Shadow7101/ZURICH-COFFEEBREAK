namespace CoffeeBreak.Domain.Model.More;

/// <summary>
/// Identidades de sistema (seed). O usuário admin@br.zurich.com e o perfil Administrador têm direitos imutáveis
/// e sempre concedidos: a autorização trata o Administrador como acesso total, sem consultar privilégios.
/// </summary>
public static class ProtectedAccounts
{
    /// <summary>Identificado pelo Id, nunca pelo e-mail.</summary>
    public static readonly Guid AdminUserId = Guid.Parse("DA304DC7-E3FD-49E2-81C6-697A414EDE45");
    public const string AdminEmail = "admin@br.zurich.com";

    public static readonly Guid DefaultUnitId = Guid.Parse("7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1B01");
    public static readonly Guid DefaultTeamId = Guid.Parse("7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1C01");

    public const string AdministratorRoleName = "Administrador";
    public static readonly Guid AdministratorRoleId = Guid.Parse("7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1A01");
    /// <summary>Perfil padrão de quem se cadastra sozinho.</summary>
    public static readonly Guid UserRoleId = Guid.Parse("7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1A02");

    /// <summary>Administradores do módulo Coffee Break.</summary>
    public static readonly Guid FacilitiesRoleId = Guid.Parse("7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1A03");
    /// <summary>Confirma a entrega dos pedidos.</summary>
    public static readonly Guid ReceivingRoleId = Guid.Parse("7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1A04");

    /// <summary>Unidade e equipe iniciais, aos quais o Admin é vinculado.</summary>
    public const string DefaultUnitName = "Unidade Administrativa";
    public const string DefaultTeamName = "Equipe Administrativa";

    /// <summary>Perfis que um usuário de fornecedor não pode ter.</summary>
    public static readonly Guid[] InternalRoleIds = [AdministratorRoleId, UserRoleId, FacilitiesRoleId, ReceivingRoleId];

    public static bool IsProtectedUser(Guid userId) => userId == AdminUserId;
}
