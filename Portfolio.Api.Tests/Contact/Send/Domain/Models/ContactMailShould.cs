using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Shared.Domain.Errors;
using Portfolio.Api.Tests.Contact.Send.Domain.Builders;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Domain.Models;

public class ContactMailShould
{
    [Fact]
    public void GoToTheOwnerToBeAnsweredToWhoeverWrote()
    {
        const string visitor = "ada@example.com";

        ContactMail.Create(ContactMessageBuilder.Build(visitor, "I need a web"), "web@portfolio.test", "owner@portfolio.test")
            .Match(
                mail =>
                {
                    mail.GetFrom().ShouldBe("web@portfolio.test");
                    mail.GetTo().ShouldBe("owner@portfolio.test");
                    mail.GetReplyTo().ShouldBe(visitor);
                    mail.GetSubject().ShouldBe("New message from the portfolio");
                    mail.GetText().ShouldContain("I need a web");
                },
                error => error.ShouldBeNull()
            );
    }

    [Theory]
    [InlineData("web", "owner@portfolio.test")]
    [InlineData("web@portfolio.test", "")]
    public void NotAllowAWrongAddressOfTheWeb(string sender, string recipient)
    {
        ContactMail.Create(ContactMessageBuilder.Build(), sender, recipient)
            .Match(
                mail => mail.ShouldBeNull(),
                error => error.ShouldBeOfType<ValidationError>()
            );
    }
}
