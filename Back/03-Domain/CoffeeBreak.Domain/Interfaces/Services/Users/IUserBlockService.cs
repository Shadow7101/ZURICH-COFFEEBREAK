namespace CoffeeBreak.Domain.Interfaces.Services.Users;

/// <summary>Bloqueio de contas pelo administrador (não confundir com o bloqueio temporário por senhas erradas).</summary>
public interface IUserBlockService
{
    /// <summary>Impede o acesso e encerra as sessões do usuário.</summary>
    Task Block(Guid Id, Guid currentUserId, CancellationToken cancellationToken);

    /// <summary>Libera o acesso, inclusive o bloqueio por tentativas. O usuário precisa entrar de novo.</summary>
    Task Unblock(Guid Id, Guid currentUserId, CancellationToken cancellationToken);
}
