using LanguageExt;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Contact.Send.Domain.Ports;
using Portfolio.Api.Contact.Send.Infrastructure.Models;
using Portfolio.Api.Contact.Send.Infrastructure.Options;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Infrastructure.Adapters;

public class SmtpMailClient(ContactOptions options) : IMailClient
{
    private const int TimeoutMilliseconds = 10_000;

    public async Task<Either<DomainError, Unit>> Send(ContactMail mail)
    {
        var smtp = options.Smtp;
        try
        {
            await using var client = new SmtpClient();
            client.Timeout = TimeoutMilliseconds;
            await client.ConnectAsync(smtp.Host, smtp.Port, ToSocketOptions(smtp.Security));
            var needsAuthentication = !string.IsNullOrEmpty(smtp.Username);
            if (needsAuthentication)
            {
                await client.AuthenticateAsync(smtp.Username, smtp.Password);
            }

            await client.SendAsync(new SendRequest(SmtpMail.ToMimeMessage(mail)));
            await client.DisconnectAsync(true).ContinueWith(_ => { });
            return Unit.Default;
        }
        catch (Exception exception)
        {
            return new ServiceUnavailableError("The mail server cannot take the message", exception);
        }
    }

    private static SecureSocketOptions ToSocketOptions(SmtpSecurity security) => security switch
    {
        SmtpSecurity.None => SecureSocketOptions.None,
        SmtpSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
        _ => SecureSocketOptions.StartTls
    };
}
