using LanguageExt;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Contact.Send.Domain.Ports;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Infrastructure.Adapters;

public class RetryingMailClient(IMailClient mailClient, IReadOnlyList<TimeSpan> pauses) : IMailClient
{
    public async Task<Either<DomainError, Unit>> Send(ContactMail mail)
    {
        var result = await mailClient.Send(mail);
        foreach (var pause in pauses)
        {
            if (result.IsRight)
            {
                break;
            }

            await Task.Delay(pause);
            result = await mailClient.Send(mail);
        }

        return result;
    }
}
