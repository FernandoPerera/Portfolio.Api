using Portfolio.Api.Contact.Send.Application.UseCases;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Contact.Send.Infrastructure.Queues;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Infrastructure.Services;

public class ContactMessageDeliveryService(
    ContactMessageQueue queue,
    ContactMessageDeliverer deliverer,
    ILogger<ContactMessageDeliveryService> logger
) : IHostedService
{
    private Task _delivering = Task.CompletedTask;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _delivering = Task.Run(DeliverAll, CancellationToken.None);
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        queue.Close();
        await Task.WhenAny(_delivering, Task.Delay(Timeout.Infinite, cancellationToken));

        var undelivered = queue.CountPending();
        if (undelivered > 0)
        {
            logger.LogError("{Count} contact messages were left undelivered", undelivered);
        }
    }

    private async Task DeliverAll()
    {
        await foreach (var message in queue.ReadAll())
        {
            await Deliver(message);
        }
    }

    private async Task Deliver(ContactMessage message)
    {
        var result = await deliverer.Execute(message);
        result.IfLeft(error => logger.LogError(
            (error as ServiceUnavailableError)?.Cause,
            "A contact message could not be delivered"
        ));
    }
}
