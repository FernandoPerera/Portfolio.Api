using Portfolio.Api.Contact.Send.Infrastructure.Queues;
using Portfolio.Api.Tests.Contact.Send.Domain.Builders;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Infrastructure.Queues;

public class ContactMessageQueueShould
{
    [Fact]
    public async Task KeepTheMessagesUntilTheyAreRead()
    {
        var queue = new ContactMessageQueue();
        var message = ContactMessageBuilder.Build();

        queue.TryEnqueue(message).ShouldBeTrue();
        queue.Close();

        var pending = new List<object>();
        await foreach (var read in queue.ReadAll())
        {
            pending.Add(read);
        }

        pending.ShouldHaveSingleItem().ShouldBeSameAs(message);
    }

    [Fact]
    public void RejectAMessageWhenTooManyAreWaiting()
    {
        var queue = new ContactMessageQueue(capacity: 1);
        queue.TryEnqueue(ContactMessageBuilder.Build());

        queue.TryEnqueue(ContactMessageBuilder.Build()).ShouldBeFalse();
        queue.CountPending().ShouldBe(1);
    }
}
