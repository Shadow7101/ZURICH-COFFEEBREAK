using System.Security.Cryptography;
using System.Text;
using CoffeeBreak.Persistence.Security;
using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Interfaces.Services.Security;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.Extensions.Logging;

namespace CoffeeBreak.Application.Security;

/// <summary>
/// Sessão no servidor, identificada por um valor opaco no cookie, com um token CSRF próprio. Mensagens genéricas (sem revelar quais e-mails existem),
/// bloqueio por tentativas, tokens gravados apenas como hash e fim das sessões na troca de senha.
/// </summary>
public class AuthService : IAuthService
{
    public const int MaxFailedLoginAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    public const int ResetCodeMaxAttempts = 5;
    public static readonly TimeSpan ResetCodeLifetime = TimeSpan.FromMinutes(15);

    // Limites por conta: o limite por IP não impede quem troca de endereço de pedir códigos novos para adivinhar um.
    public const int ResetCodesPerHour = 3;
    public const int ResetCodesPerDay = 10;

    private const string InvalidCredentials = "E-mail ou senha inválidos.";
    private const string InvalidSession = "Sessão inválida ou expirada. Faça login novamente.";
    private const string InvalidResetCode = "Código inválido ou expirado.";

    // Verificado quando o e-mail não existe, para o tempo de resposta não denunciar isso.
    private static readonly Lazy<string> DummyHash = new(() => PasswordHasher.Hash(Guid.NewGuid().ToString()));

    private readonly IAuthRepository _repository;
    private readonly SessionSettings _session;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IAuthRepository repository, SessionSettings session, IEmailSender emailSender, ILogger<AuthService> logger)
    {
        _repository = repository;
        _session = session;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task<SessionInfo?> GetSession(string token, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var session = await _repository.FindSession(Hash(token), cancellationToken);
        if (session?.CsrfToken == null || !session.IsActive(now)
            || session.LastUsedAt == null || session.LastUsedAt.Value.Add(_session.Idle) <= now)
            return null;

        // Revogação imediata: usuário excluído, inativo ou que trocou de senha perde a sessão.
        var user = session.User;
        if (session.UserId != null && (user == null || user.IsDeleted || !user.IsActive || user.SecurityStamp != session.SecurityStamp))
            return null;

        // No máximo uma gravação por minuto para renovar o prazo de inatividade.
        if (now - session.LastUsedAt.Value >= TimeSpan.FromMinutes(1))
            await _repository.Touch(session.Id, now, cancellationToken);

        return new SessionInfo(session.Id, session.UserId, session.CsrfToken, user?.MustChangePassword ?? false);
    }

    public Task<SessionTicket> StartAnonymousSession(string? ipAddress, CancellationToken cancellationToken)
        => CreateSession(null, ipAddress, cancellationToken);

    public async Task<SessionTicket> Login(LoginRequest request, Guid? currentSessionId, string? ipAddress, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var user = await _repository.FindByEmail(request.Email.Trim(), cancellationToken);

        if (user == null)
        {
            PasswordHasher.Verify(request.Password, DummyHash.Value);
            throw new UnauthorizedException(InvalidCredentials);
        }

        if (user.IsLockedOut(now))
            throw new UnauthorizedException(InvalidCredentials);

        if (!PasswordHasher.Verify(request.Password, user.PasswordHash))
        {
            await _repository.RegisterFailedLogin(user.Id, MaxFailedLoginAttempts, now.Add(LockoutDuration), cancellationToken);
            _logger.LogWarning("Senha inválida para {UserId}. IP {Ip}", user.Id, ipAddress);
            throw new UnauthorizedException(InvalidCredentials);
        }

        if (!user.IsActive)
            throw new UnauthorizedException(InvalidCredentials);

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastLoginAt = now;

        // Contra fixação de sessão: a anterior nunca é promovida a autenticada.
        if (currentSessionId != null)
            await _repository.TryRevoke(currentSessionId.Value, now, cancellationToken);
        return await CreateSession(user, ipAddress, cancellationToken);
    }

    public Task Logout(Guid sessionId, CancellationToken cancellationToken)
        => _repository.TryRevoke(sessionId, DateTime.UtcNow, cancellationToken);

    public async Task ForgotPassword(ForgotPasswordRequest request, string? ipAddress, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var user = await _repository.FindByEmail(request.Email.Trim(), cancellationToken);
        if (user == null || !user.IsActive)
            return; // a resposta ao cliente é sempre a mesma

        // Sem revogar nem enviar: o último código continua valendo.
        if (await _repository.CountPasswordResets(user.Id, now.AddHours(-1), cancellationToken) >= ResetCodesPerHour
            || await _repository.CountPasswordResets(user.Id, now.AddDays(-1), cancellationToken) >= ResetCodesPerDay)
        {
            _logger.LogWarning("Limite de códigos de recuperação atingido para {UserId}. IP {Ip}", user.Id, ipAddress);
            return;
        }

        await _repository.RevokeAll(user.Id, UserTokenType.PasswordReset, now, cancellationToken);

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        _repository.Add(NewToken(user.Id, UserTokenType.PasswordReset, HashResetCode(user.Id, code), now.Add(ResetCodeLifetime), ipAddress));
        await _repository.SaveChanges(cancellationToken);

        await _emailSender.Send(user.Email, "Código de recuperação de senha",
            $"Olá, {user.FirstName}!\n\nSeu código para redefinir a senha é: {code}\n" +
            $"Ele expira em {ResetCodeLifetime.TotalMinutes:0} minutos e só pode ser usado uma vez.\n\n" +
            "Se você não pediu a recuperação, ignore este e-mail.", cancellationToken);
    }

    public Task VerifyResetCode(VerifyResetCodeRequest request, CancellationToken cancellationToken)
        => CheckResetCode(request, DateTime.UtcNow, cancellationToken);

    public async Task ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var (user, token) = await CheckResetCode(request, now, cancellationToken);

        if (!await _repository.TryRevoke(token.Id, now, cancellationToken))
            throw new BusinessException(InvalidResetCode);

        await SetPassword(user, request.NewPassword, now, cancellationToken);
        await _repository.SaveChanges(cancellationToken);
    }

    public async Task<SessionTicket> ChangePassword(Guid userId, ChangePasswordRequest request, string? ipAddress, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var user = await _repository.FindById(userId, cancellationToken)
            ?? throw new UnauthorizedException(InvalidSession);

        // Também conta para o bloqueio: uma sessão roubada não pode servir para adivinhar a senha.
        if (user.IsLockedOut(now))
            throw new BusinessException("Senha atual incorreta.");
        if (!PasswordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            await _repository.RegisterFailedLogin(user.Id, MaxFailedLoginAttempts, now.Add(LockoutDuration), cancellationToken);
            throw new BusinessException("Senha atual incorreta.");
        }
        if (request.NewPassword == request.CurrentPassword)
            throw new BusinessException("A nova senha deve ser diferente da atual.");

        await SetPassword(user, request.NewPassword, now, cancellationToken);
        return await CreateSession(user, ipAddress, cancellationToken);
    }

    public async Task<AuthUser?> GetCurrentUser(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _repository.FindById(userId, cancellationToken);
        return user == null || !user.IsActive ? null : ToAuthUser(user);
    }

    public async Task<ProfileResponse> GetProfile(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _repository.FindById(userId, cancellationToken)
            ?? throw new UnauthorizedException(InvalidSession);
        return new ProfileResponse
        {
            FirstName = user.FirstName,
            LastName = user.LastName,
            Position = user.Position,
            MobilePhone = user.MobilePhone,
            BirthDate = user.BirthDate,
            Cpf = user.Cpf,
            Version = user.RowVersion
        };
    }

    public async Task UpdateProfile(Guid userId, ProfileRequest request, CancellationToken cancellationToken)
    {
        var user = await _repository.FindById(userId, cancellationToken)
            ?? throw new UnauthorizedException(InvalidSession);
        if (request.Version == null)
            throw new BusinessException("Informe a versão do registro. Recarregue a tela.");
        if (!user.RowVersion.AsSpan().SequenceEqual(request.Version))
            throw new ConcurrencyException();

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.Position = request.Position.Trim();
        user.MobilePhone = string.IsNullOrWhiteSpace(request.MobilePhone) ? null : request.MobilePhone.Trim();
        user.BirthDate = request.BirthDate;
        user.Cpf = PersonRules.Digits(request.Cpf);
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedById = user.Id;
        await _repository.SaveChanges(cancellationToken);
    }

    private async Task<(User User, UserToken Token)> CheckResetCode(VerifyResetCodeRequest request, DateTime now,
        CancellationToken cancellationToken)
    {
        var user = await _repository.FindByEmail(request.Email.Trim(), cancellationToken);
        if (user == null || !user.IsActive)
            throw new BusinessException(InvalidResetCode);

        // Só o código mais recente: esgotado ou vencido, um anterior não volta a valer.
        var token = await _repository.FindLatestPasswordReset(user.Id, cancellationToken);
        if (token == null || !token.IsActive(now))
            throw new BusinessException(InvalidResetCode);

        // A tentativa é reservada antes da conferência: requisições simultâneas não passam do limite.
        if (!await _repository.TryReserveResetAttempt(token.Id, ResetCodeMaxAttempts, cancellationToken))
            throw new BusinessException(InvalidResetCode);

        var informed = Encoding.ASCII.GetBytes(HashResetCode(user.Id, request.Code));
        if (!CryptographicOperations.FixedTimeEquals(informed, Encoding.ASCII.GetBytes(token.TokenHash)))
        {
            await _repository.RevokeExhaustedReset(token.Id, ResetCodeMaxAttempts, now, cancellationToken);
            throw new BusinessException(InvalidResetCode);
        }

        // Acertar não gasta tentativa: a tela confere o código antes de enviar a nova senha.
        await _repository.ReleaseResetAttempt(token.Id, cancellationToken);
        return (user, token);
    }

    private async Task SetPassword(User user, string password, DateTime now, CancellationToken cancellationToken)
    {
        user.PasswordHash = PasswordHasher.Hash(password);
        user.SecurityStamp = Guid.NewGuid(); // invalida as sessões já abertas
        user.MustChangePassword = false;
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.UpdatedAt = now;
        user.UpdatedById = user.Id;
        await _repository.RevokeAll(user.Id, UserTokenType.Session, now, cancellationToken);
    }

    private async Task<SessionTicket> CreateSession(User? user, string? ipAddress, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var token = RandomValue();
        var expiresAt = now.Add(user == null ? _session.Idle : _session.Absolute);

        var session = NewToken(user?.Id, UserTokenType.Session, Hash(token), expiresAt, ipAddress);
        session.CsrfToken = RandomValue(); // independente do identificador da sessão
        session.SecurityStamp = user?.SecurityStamp;
        session.LastUsedAt = now;
        _repository.Add(session);
        await _repository.SaveChanges(cancellationToken);

        return new SessionTicket(token, session.CsrfToken, expiresAt, user == null ? null : ToAuthUser(user));
    }

    /// <summary>256 bits aleatórios, em base64 sem os caracteres reservados.</summary>
    private static string RandomValue()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static UserToken NewToken(Guid? userId, UserTokenType type, string hash, DateTime expiresAt, string? ipAddress) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Type = type,
        TokenHash = hash,
        CreatedAt = DateTime.UtcNow,
        ExpiresAt = expiresAt,
        CreatedByIp = ipAddress
    };

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    // O código é curto: o Id do usuário no hash evita colisão entre usuários.
    private static string HashResetCode(Guid userId, string code) => Hash($"{userId:N}:{code}");

    private static AuthUser ToAuthUser(User user) => new()
    {
        Id = user.Id,
        FirstName = user.FirstName,
        LastName = user.LastName,
        FullName = user.FullName,
        Email = user.Email,
        Position = user.Position,
        MustChangePassword = user.MustChangePassword
    };
}
