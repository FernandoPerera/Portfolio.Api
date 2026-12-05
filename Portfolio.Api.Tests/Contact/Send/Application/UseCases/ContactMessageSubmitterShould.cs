using LanguageExt;
using NSubstitute;
using Portfolio.Api.Contact.Send.Application.Dtos;
using Portfolio.Api.Contact.Send.Application.UseCases;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Contact.Send.Domain.Ports;
using Portfolio.Api.Tests.Shared.Extensions;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Application.UseCases;

public class ContactMessageSubmitterShould
{
    private readonly IContactMessagePublisher _publisher = Substitute.For<IContactMessagePublisher>();

    [Fact]
    public async Task AnnounceTheMessage()
    {
        _publisher.Publish(Arg.Any<ContactMessage>()).Returns(Unit.Default);
        var submitter = new ContactMessageSubmitter(_publisher);
        var info = new ContactMessageInfo("ada@example.com", "I need a web");

        var result = await submitter.Execute(info);

        result.Match(
            unit =>
            {
                unit.ShouldBeUnit();
                _publisher.Received(1).Publish(Arg.Is<ContactMessage>(message =>
                    message.GetEmail() == info.Email && message.GetBody() == info.Message));
            },
            error => error.ShouldBeNull()
        );
    }
}
