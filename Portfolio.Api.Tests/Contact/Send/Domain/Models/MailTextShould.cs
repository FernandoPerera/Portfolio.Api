using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Shared.Domain.Errors;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Domain.Models;

public class MailTextShould
{
    [Fact]
    public void TellWhoWritesAndThenWhatIsSaid()
    {
        MailText.Create("ada@example.com", "I need a web")
            .Match(
                text => text.ToString().ShouldBe("From: ada@example.com\n\nI need a web"),
                error => error.ShouldBeNull()
            );
    }

    [Theory]
    [InlineData("", "I need a web")]
    [InlineData("ada@example.com", "")]
    public void NotAllowAMissingPart(string email, string body)
    {
        MailText.Create(email, body)
            .Match(
                text => text.ShouldBeNull(),
                error => error.ShouldBeOfType<ValidationError>()
            );
    }
}
