using LanguageExt;
using Portfolio.Api.Contact.Send.Application.Dtos;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Contact.Send.Domain.Ports;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Application.UseCases;

public class ContactMessageSubmitter(IContactMessagePublisher publisher)
{
    public async Task<Either<DomainError, Unit>> Execute(ContactMessageInfo info)
    {
        return await (
            from message in ContactMessage.Create(info.Email, info.Message).ToAsync()
            from result in publisher.Publish(message).ToAsync()
            select result
        );
    }
}
