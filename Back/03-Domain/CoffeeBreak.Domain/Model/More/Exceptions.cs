namespace CoffeeBreak.Domain.Model.More;

/// <summary>Registro não encontrado (mapeado para HTTP 404).</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>Violação de regra de negócio (mapeado para HTTP 400/409).</summary>
public class BusinessException(string message) : Exception(message);

/// <summary>Usuário autenticado sem permissão (mapeado para HTTP 403).</summary>
public class ForbiddenException(string message) : Exception(message);

/// <summary>Falha de autenticação (mapeado para HTTP 401). A mensagem deve ser genérica para não vazar informações.</summary>
public class UnauthorizedException(string message) : Exception(message);


/// <summary>Outra pessoa gravou o registro depois que ele foi lido.</summary>
public class ConcurrencyException() : Exception(Text)
{
    public const string Text = "O registro foi alterado por outra pessoa. Feche, abra novamente e refaça a alteração.";
}
