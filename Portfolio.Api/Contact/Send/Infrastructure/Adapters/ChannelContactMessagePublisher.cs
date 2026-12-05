using LanguageExt;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Contact.Send.Domain.Ports;
using Portfolio.Api.Contact.Send.Infrastructure.Queues;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Infrastructure.Adapters;

public class ChannelContactMessagePublisher(ContactMessageQueue queue) : IContactMessagePublisher
{
    public Task<Either<DomainError, Unit>> Publish(ContactMessage message)
    {
        Either<DomainError, Unit> result = queue.TryEnqueue(message)
            ? Unit.Default
            : new ServiceUnavailableError("The message cannot be accepted right now");

        return Task.FromResult(result);
    }
}
