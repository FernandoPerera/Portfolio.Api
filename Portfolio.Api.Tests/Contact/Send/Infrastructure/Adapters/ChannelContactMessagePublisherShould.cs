using Portfolio.Api.Contact.Send.Infrastructure.Adapters;
using Portfolio.Api.Contact.Send.Infrastructure.Queues;
using Portfolio.Api.Shared.Domain.Errors;
using Portfolio.Api.Tests.Contact.Send.Domain.Builders;
using Portfolio.Api.Tests.Shared.Extensions;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Infrastructure.Adapters;

public class ChannelContactMessagePublisherShould
{
    [Fact]
    public async Task LeaveTheMessageToBeDelivered()
    {
        var queue = new ContactMessageQueue();

        var result = await new ChannelContactMessagePublisher(queue).Publish(ContactMessageBuilder.Build());

        result.Match(
            unit =>
            {
                unit.ShouldBeUnit();
                queue.CountPending().ShouldBe(1);
            },
            error => error.ShouldBeNull()
        );
    }

    [Fact]
    public async Task FailWhenThereIsNoRoomForTheMessage()
    {
        var queue = new ContactMessageQueue(capacity: 1);
        queue.TryEnqueue(ContactMessageBuilder.Build());

        var result = await new ChannelContactMessagePublisher(queue).Publish(ContactMessageBuilder.Build());

        result.Match(
            _ => Assert.Fail("It should have failed"),
            error => error.ShouldBeOfType<ServiceUnavailableError>()
        );
    }
}
