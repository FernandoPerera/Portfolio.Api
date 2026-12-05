using System.Net.Http.Json;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Portfolio.Api.Contact.Send.Infrastructure.Adapters;
using Portfolio.Api.Contact.Send.Infrastructure.Options;
using Portfolio.Api.Shared.Domain.Errors;
using Portfolio.Api.Tests.Contact.Send.Domain.Builders;
using Portfolio.Api.Tests.Shared.Extensions;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Infrastructure.Adapters;

public class SmtpMailClientShould : IAsyncLifetime
{
    private const int SmtpPort = 1025;
    private const int InboxPort = 8025;

    private readonly IContainer _mailpit = new ContainerBuilder("axllent/mailpit:v1.27")
        .WithPortBinding(SmtpPort, true)
        .WithPortBinding(InboxPort, true)
        .WithWaitStrategy(Wait.ForUnixContainer()
            .UntilHttpRequestIsSucceeded(request => request.ForPort(InboxPort).ForPath("/api/v1/info")))
        .Build();

    public Task InitializeAsync() => _mailpit.StartAsync();

    public Task DisposeAsync() => _mailpit.DisposeAsync().AsTask();

    private static SmtpMailClient ClientTo(string host, int port) =>
        new(new ContactOptions
        {
            Smtp = new SmtpOptions { Host = host, Port = port, Security = SmtpSecurity.None }
        });

    [Fact]
    public async Task HandTheMailToTheServer()
    {
        var mail = ContactMailBuilder.Build();
        var client = ClientTo(_mailpit.Hostname, _mailpit.GetMappedPublicPort(SmtpPort));

        var result = await client.Send(mail);

        result.Match(unit => unit.ShouldBeUnit(), error => error.ShouldBeNull());
        using var inbox = new HttpClient
        {
            BaseAddress = new Uri($"http://{_mailpit.Hostname}:{_mailpit.GetMappedPublicPort(InboxPort)}")
        };
        var received = await inbox.GetFromJsonAsync<JsonElement>("/api/v1/message/latest");
        received.GetProperty("To")[0].GetProperty("Address").GetString().ShouldBe(mail.GetTo());
        received.GetProperty("Subject").GetString().ShouldBe(mail.GetSubject());
        received.GetProperty("Text").GetString().ShouldNotBeNull().ShouldContain("I need a web");
    }

    [Fact]
    public async Task FailWhenTheMailServerCannotBeReached()
    {
        var result = await ClientTo("localhost", 1).Send(ContactMailBuilder.Build());

        result.Match(
            _ => Assert.Fail("It should have failed"),
            error => error.ShouldBeOfType<ServiceUnavailableError>().Cause.ShouldNotBeNull()
        );
    }
}
