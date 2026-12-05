using System.Threading.Channels;
using Portfolio.Api.Contact.Send.Domain.Models;

namespace Portfolio.Api.Contact.Send.Infrastructure.Queues;

public class ContactMessageQueue(int capacity = ContactMessageQueue.DefaultCapacity)
{
    public const int DefaultCapacity = 100;

    private readonly Channel<ContactMessage> _channel = Channel.CreateBounded<ContactMessage>(capacity);

    public bool TryEnqueue(ContactMessage message) => _channel.Writer.TryWrite(message);

    public IAsyncEnumerable<ContactMessage> ReadAll() => _channel.Reader.ReadAllAsync();

    public int CountPending() => _channel.Reader.Count;

    public void Close() => _channel.Writer.TryComplete();
}
