using LanguageExt;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Domain.Ports;

public interface IMailClient
{
    Task<Either<DomainError, Unit>> Send(ContactMail mail);
}
