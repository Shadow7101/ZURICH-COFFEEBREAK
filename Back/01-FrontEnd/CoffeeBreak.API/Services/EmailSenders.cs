using System.Net;
using System.Net.Mail;
using CoffeeBreak.Domain.Interfaces.Services.Security;
using Microsoft.Extensions.Options;

namespace CoffeeBreak.API.Services;

public class SmtpOptions
{
    public const string SectionName = "Smtp";
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string From { get; set; } = "no-reply@localhost";
    public string? UserName { get; set; }
    public string? Password { get; set; }
}

public class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    public async Task Send(string to, string subject, string body, CancellationToken cancellationToken)
    {
        var smtp = options.Value;
        using var client = new SmtpClient(smtp.Host, smtp.Port) { EnableSsl = smtp.EnableSsl };
        if (!string.IsNullOrWhiteSpace(smtp.UserName))
            client.Credentials = new NetworkCredential(smtp.UserName, smtp.Password);
        using var message = new MailMessage(smtp.From, to, subject, body);
        await client.SendMailAsync(message, cancellationToken);
    }
}

/// <summary>SOMENTE desenvolvimento: escreve o e-mail no log (inclusive o código de recuperação).</summary>
public class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task Send(string to, string subject, string body, CancellationToken cancellationToken)
    {
        logger.LogInformation("E-mail para {To}: {Subject}\n{Body}", to, subject, body);
        return Task.CompletedTask;
    }
}
