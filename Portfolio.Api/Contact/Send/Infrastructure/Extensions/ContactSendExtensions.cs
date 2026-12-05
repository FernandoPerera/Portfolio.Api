using Microsoft.Extensions.Options;
using Portfolio.Api.Contact.Send.Application.Dtos;
using Portfolio.Api.Contact.Send.Application.UseCases;
using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Contact.Send.Domain.Ports;
using Portfolio.Api.Contact.Send.Infrastructure.Adapters;
using Portfolio.Api.Contact.Send.Infrastructure.Options;
using Portfolio.Api.Contact.Send.Infrastructure.Queues;
using Portfolio.Api.Contact.Send.Infrastructure.Services;

namespace Portfolio.Api.Contact.Send.Infrastructure.Extensions;

public static class ContactSendExtensions
{
    public static void AddContactSend(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ContactOptions>()
            .Bind(configuration.GetSection(ContactOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => IsAddress(options.Sender), "Contact:Sender must be an email address")
            .Validate(options => IsAddress(options.Recipient), "Contact:Recipient must be an email address")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<ContactOptions>>().Value);
        services.AddSingleton(provider => ToAddresses(provider.GetRequiredService<ContactOptions>()));

        services.AddSingleton(_ => new ContactMessageQueue());
        services.AddSingleton<IContactMessagePublisher, ChannelContactMessagePublisher>();
        services.AddSingleton<SmtpMailClient>();
        services.AddSingleton<IMailClient>(provider => new RetryingMailClient(
            provider.GetRequiredService<SmtpMailClient>(),
            provider.GetRequiredService<ContactOptions>().Retry.GetPauses()
        ));
        services.AddSingleton<ContactMessageDeliverer>();
        services.AddScoped<ContactMessageSubmitter>();
        services.AddHostedService<ContactMessageDeliveryService>();
    }

    private static bool IsAddress(string address) => EmailAddress.Create(address).IsRight;

    private static ContactAddresses ToAddresses(ContactOptions options) => new(options.Sender, options.Recipient);
}
