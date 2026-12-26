namespace CoffeeBreak.Domain.Interfaces.Services.Security;

public interface IEmailSender
{
    Task Send(string to, string subject, string body, CancellationToken cancellationToken);
}
