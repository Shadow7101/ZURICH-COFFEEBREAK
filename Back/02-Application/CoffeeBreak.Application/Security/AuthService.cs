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
/// JWT de curta duração + refresh token opaco com rotação. Mensagens genéricas (sem revelar quais e-mails existem),
/// bloqueio por tentativas, tokens gravados apenas como hash e fim das sessões na troca de senha.
/// </summary>
public class AuthService : IAuthService
{
    public const int MaxFailedLoginAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    public const int ResetCodeMaxAttempts = 5;
    public static readonly TimeSpan ResetCodeLifetime = TimeSpan.FromMinutes(15);

    private const string InvalidCredentials = "E-mail ou senha inválidos.";
    private const string InvalidSession = "Sessão inválida ou expirada. Faça login novamente.";
    private const string InvalidResetCode = "Código inválido ou expirado.";

    // Verificado quando o e-mail não existe, para o tempo de resposta não denunciar isso.
    private static readonly Lazy<string> DummyHash = new(() => PasswordHasher.Hash(Guid.NewGuid().ToString()));

    private readonly IAuthRepository _repository;
    private readonly ITokenService _tokenService;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IAuthRepository repository, ITokenService tokenService, IEmailSender emailSender, ILogger<AuthService> logger)
    {
        _repository = repository;
        _tokenService = tokenService;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task<AuthResponse> Login(LoginRequest request, string? ipAddress, CancellationToken cancellationToken)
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
        return await IssueTokens(user, ipAddress, cancellationToken);
    }

    public async Task<AuthResponse> Refresh(RefreshTokenRequest request, string? ipAddress, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var stored = await _repository.FindRefreshToken(Hash(request.RefreshToken), cancellationToken);
        if (stored?.User == null)
            throw new UnauthorizedException(InvalidSession);

        // Reuso de um token já trocado indica roubo: encerra todas as sessões.
        if (stored.RevokedAt != null || !await _repository.TryRevoke(stored.Id, now, cancellationToken))
        {
            _logger.LogWarning("Reuso de refresh token para {UserId}. IP {Ip}", stored.UserId, ipAddress);
            await _repository.RevokeAll(stored.UserId, UserTokenType.RefreshToken, now, cancellationToken);
            throw new UnauthorizedException(InvalidSession);
        }

        var user = stored.User;
        if (stored.ExpiresAt <= now || !user.IsActive || user.IsDeleted || user.IsLockedOut(now))
            throw new UnauthorizedException(InvalidSession);

        return await IssueTokens(user, ipAddress, cancellationToken);
    }

    public async Task Logout(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var stored = await _repository.FindRefreshToken(Hash(request.RefreshToken), cancellationToken);
        if (stored != null)
            await _repository.TryRevoke(stored.Id, DateTime.UtcNow, cancellationToken);
    }

    public async Task ForgotPassword(ForgotPasswordRequest request, string? ipAddress, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var user = await _repository.FindByEmail(request.Email.Trim(), cancellationToken);
        if (user == null || !user.IsActive)
            return; // a resposta ao cliente é sempre a mesma

        await _repository.RevokeAll(user.Id, UserTokenType.PasswordReset, now, cancellationToken);

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        _repository.Add(NewToken(user.Id, UserTokenType.PasswordReset, HashResetCode(user.Id, code), now.Add(ResetCodeLifetime), ipAddress));
        await _repository.SaveChanges(cancellationToken);

        await _emailSender.Send(user.Email, "Código de recuperação de senha",
            $"Olá, {user.FirstName}!\n\nSeu código para redefinir a senha é: {code}\n" +
            $"Ele expira em {ResetCodeLifetime.TotalMinutes:0} minutos e só pode ser usado uma vez.\n\n" +
            "Se você não pediu a recuperação, ignore este e-mail.", cancellationToken);
    }

    public async Task ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var user = await _repository.FindByEmail(request.Email.Trim(), cancellationToken);
        if (user == null || !user.IsActive)
            throw new BusinessException(InvalidResetCode);

        var token = await _repository.FindActivePasswordReset(user.Id, now, cancellationToken)
            ?? throw new BusinessException(InvalidResetCode);

        var informed = Encoding.ASCII.GetBytes(HashResetCode(user.Id, request.Code));
        if (!CryptographicOperations.FixedTimeEquals(informed, Encoding.ASCII.GetBytes(token.TokenHash)))
        {
            await _repository.RegisterFailedReset(token.Id, ResetCodeMaxAttempts, now, cancellationToken);
            throw new BusinessException(InvalidResetCode);
        }

        if (!await _repository.TryRevoke(token.Id, now, cancellationToken))
            throw new BusinessException(InvalidResetCode);

        await SetPassword(user, request.NewPassword, now, cancellationToken);
        await _repository.SaveChanges(cancellationToken);
    }

    public async Task<AuthResponse> ChangePassword(Guid userId, ChangePasswordRequest request, string? ipAddress, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var user = await _repository.FindById(userId, cancellationToken)
            ?? throw new UnauthorizedException(InvalidSession);

        // Também conta para o bloqueio: um access token roubado não pode servir para adivinhar a senha.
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
        return await IssueTokens(user, ipAddress, cancellationToken);
    }

    public async Task<AuthUser?> GetCurrentUser(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _repository.FindById(userId, cancellationToken);
        return user == null || !user.IsActive ? null : ToAuthUser(user);
    }

    private async Task SetPassword(User user, string password, DateTime now, CancellationToken cancellationToken)
    {
        user.PasswordHash = PasswordHasher.Hash(password);
        user.SecurityStamp = Guid.NewGuid(); // invalida os access tokens já emitidos
        user.MustChangePassword = false;
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.UpdatedAt = now;
        user.UpdatedById = user.Id;
        await _repository.RevokeAll(user.Id, UserTokenType.RefreshToken, now, cancellationToken);
    }

    private async Task<AuthResponse> IssueTokens(User user, string? ipAddress, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var (accessToken, accessExpires) = _tokenService.CreateAccessToken(user);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var refreshExpires = now.Add(_tokenService.RefreshTokenLifetime);

        _repository.Add(NewToken(user.Id, UserTokenType.RefreshToken, Hash(refreshToken), refreshExpires, ipAddress));
        await _repository.SaveChanges(cancellationToken);

        return new AuthResponse
        {
            AccessToken = accessToken,
            AccessTokenExpiresAt = accessExpires,
            RefreshToken = refreshToken,
            RefreshTokenExpiresAt = refreshExpires,
            User = ToAuthUser(user)
        };
    }

    private static UserToken NewToken(Guid userId, UserTokenType type, string hash, DateTime expiresAt, string? ipAddress) => new()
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
