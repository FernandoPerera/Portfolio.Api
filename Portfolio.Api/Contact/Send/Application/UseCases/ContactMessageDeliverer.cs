using LanguageExt;
using Portfolio.Api.Contact.Send.Application.Dtos;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Contact.Send.Domain.Ports;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Application.UseCases;

public class ContactMessageDeliverer(IMailClient mailClient, ContactAddresses addresses)
{
    public async Task<Either<DomainError, Unit>> Execute(ContactMessage message)
    {
        return await (
            from mail in ContactMail.Create(message, addresses.Sender, addresses.Recipient).ToAsync()
            from result in mailClient.Send(mail).ToAsync()
            select result
        );
    }
}
