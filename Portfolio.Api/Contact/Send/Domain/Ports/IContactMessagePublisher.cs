using LanguageExt;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Domain.Ports;

public interface IContactMessagePublisher
{
    Task<Either<DomainError, Unit>> Publish(ContactMessage message);
}
