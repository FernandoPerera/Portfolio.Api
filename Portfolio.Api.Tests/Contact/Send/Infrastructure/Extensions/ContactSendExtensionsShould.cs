using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Portfolio.Api.Contact.Send.Infrastructure.Extensions;
using Portfolio.Api.Contact.Send.Infrastructure.Options;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Infrastructure.Extensions;

public class ContactSendExtensionsShould
{
    private static ContactOptions Read(string sender, string pause)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Contact:Sender"] = sender,
                ["Contact:Recipient"] = "owner@portfolio.test",
                ["Contact:Smtp:Host"] = "localhost",
                ["Contact:Retry:PausesInSeconds:0"] = pause
            })
            .Build();
        var services = new ServiceCollection();
        services.AddContactSend(configuration);

        return services.BuildServiceProvider().GetRequiredService<IOptions<ContactOptions>>().Value;
    }

    [Fact]
    public void ReadTheSettingsOfTheContact()
    {
        Read("web@portfolio.test", "5").Retry.GetPauses().ShouldBe([TimeSpan.FromSeconds(5)]);
    }

    [Theory]
    [InlineData("web@portfolio", "5")]
    [InlineData("web@portfolio.test", "-1")]
    public void RejectWrongSettings(string sender, string pause)
    {
        Should.Throw<OptionsValidationException>(() => Read(sender, pause));
    }
}
