using LanguageExt;
using NSubstitute;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Contact.Send.Domain.Ports;
using Portfolio.Api.Contact.Send.Infrastructure.Adapters;
using Portfolio.Api.Shared.Domain.Errors;
using Portfolio.Api.Tests.Contact.Send.Domain.Builders;
using Portfolio.Api.Tests.Shared.Extensions;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Infrastructure.Adapters;

public class RetryingMailClientShould
{
    private static readonly Either<DomainError, Unit> Sent = Unit.Default;
    private static readonly Either<DomainError, Unit> Failed = new ServiceUnavailableError("down");

    private readonly IMailClient _mailClient = Substitute.For<IMailClient>();
    private readonly ContactMail _mail = ContactMailBuilder.Build();

    private RetryingMailClient Retrying => new(_mailClient, [TimeSpan.Zero, TimeSpan.Zero]);

    [Fact]
    public async Task SendItOnceWhenItGoesThrough()
    {
        _mailClient.Send(_mail).Returns(Sent);

        var result = await Retrying.Send(_mail);

        result.Match(
            unit =>
            {
                unit.ShouldBeUnit();
                _mailClient.Received(1).Send(_mail);
            },
            error => error.ShouldBeNull()
        );
    }

    [Fact]
    public async Task TryAgainUntilItIsSent()
    {
        _mailClient.Send(_mail).Returns(Failed, Sent);

        var result = await Retrying.Send(_mail);

        result.Match(
            unit =>
            {
                unit.ShouldBeUnit();
                _mailClient.Received(2).Send(_mail);
            },
            error => error.ShouldBeNull()
        );
    }

    [Fact]
    public async Task GiveUpAfterTheLastPause()
    {
        _mailClient.Send(_mail).Returns(Failed);

        var result = await Retrying.Send(_mail);

        result.Match(
            _ => Assert.Fail("It should have failed"),
            error =>
            {
                error.ShouldBeOfType<ServiceUnavailableError>();
                _mailClient.Received(3).Send(_mail);
            }
        );
    }
}
