using LanguageExt;
using NSubstitute;
using Portfolio.Api.Contact.Send.Application.Dtos;
using Portfolio.Api.Contact.Send.Application.UseCases;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Contact.Send.Domain.Ports;
using Portfolio.Api.Tests.Contact.Send.Domain.Builders;
using Portfolio.Api.Tests.Shared.Extensions;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Application.UseCases;

public class ContactMessageDelivererShould
{
    private readonly IMailClient _mailClient = Substitute.For<IMailClient>();

    [Fact]
    public async Task MailTheMessageToTheOwner()
    {
        var addresses = new ContactAddresses("web@portfolio.test", "owner@portfolio.test");
        _mailClient.Send(Arg.Any<ContactMail>()).Returns(Unit.Default);
        var deliverer = new ContactMessageDeliverer(_mailClient, addresses);

        var result = await deliverer.Execute(ContactMessageBuilder.Build("ada@example.com"));

        result.Match(
            unit =>
            {
                unit.ShouldBeUnit();
                _mailClient.Received(1).Send(Arg.Is<ContactMail>(mail =>
                    mail.GetTo() == addresses.Recipient && mail.GetReplyTo() == "ada@example.com"));
            },
            error => error.ShouldBeNull()
        );
    }
}
