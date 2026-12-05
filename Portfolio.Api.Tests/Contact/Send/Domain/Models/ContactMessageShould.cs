using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Shared.Domain.Errors;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Domain.Models;

public class ContactMessageShould
{
    [Fact]
    public void BeCreated()
    {
        const string email = "ada@example.com";
        const string body = "I need a web";

        ContactMessage.Create(email, body)
            .Match(
                message =>
                {
                    message.GetEmail().ShouldBe(email);
                    message.GetBody().ShouldBe(body);
                },
                error => error.ShouldBeNull()
            );
    }

    [Theory]
    [InlineData("ada", "I need a web")]
    [InlineData("ada@example.com", "")]
    public void RejectItWhenAnyPartIsWrong(string email, string body)
    {
        ContactMessage.Create(email, body)
            .Match(
                message => message.ShouldBeNull(),
                error => error.ShouldBeOfType<ValidationError>()
            );
    }
}
