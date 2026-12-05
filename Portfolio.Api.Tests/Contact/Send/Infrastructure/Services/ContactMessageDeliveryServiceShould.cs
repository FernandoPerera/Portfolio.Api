using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using Portfolio.Api.Contact.Send.Application.Dtos;
using Portfolio.Api.Contact.Send.Application.UseCases;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Contact.Send.Domain.Ports;
using Portfolio.Api.Contact.Send.Infrastructure.Queues;
using Portfolio.Api.Contact.Send.Infrastructure.Services;
using Portfolio.Api.Shared.Domain.Errors;
using Portfolio.Api.Tests.Contact.Send.Domain.Builders;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Infrastructure.Services;

public class ContactMessageDeliveryServiceShould
{
    private readonly ContactMessageQueue _queue = new();
    private readonly IMailClient _mailClient = Substitute.For<IMailClient>();
    private readonly FakeLogger<ContactMessageDeliveryService> _logger = new();

    private ContactMessageDeliveryService Service =>
        new(_queue, new ContactMessageDeliverer(_mailClient, new ContactAddresses("web@portfolio.test", "owner@portfolio.test")), _logger);

    [Fact]
    public async Task DeliverWhatIsWaitingBeforeStopping()
    {
        _mailClient.Send(Arg.Any<ContactMail>()).Returns(Either<DomainError, Unit>.Right(Unit.Default));
        _queue.TryEnqueue(ContactMessageBuilder.Build());
        _queue.TryEnqueue(ContactMessageBuilder.Build());
        var service = Service;

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        await _mailClient.Received(2).Send(Arg.Any<ContactMail>());
        _logger.Collector.Count.ShouldBe(0);
    }

    [Fact]
    public async Task LogALostMessageWithoutWhatTheVisitorWrote()
    {
        const string email = "visitor@example.com";
        const string body = "a private message";
        _mailClient.Send(Arg.Any<ContactMail>()).Returns(
            Either<DomainError, Unit>.Left(new ServiceUnavailableError("down", new IOException("refused"))));
        _queue.TryEnqueue(ContactMessageBuilder.Build(email, body));
        var service = Service;

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Error);
        record.Exception.ShouldBeOfType<IOException>();
        record.Message.ShouldNotContain(email);
        record.Message.ShouldNotContain(body);
    }
}
