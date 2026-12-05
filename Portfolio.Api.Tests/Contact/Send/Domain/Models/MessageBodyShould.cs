using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Shared.Domain.Errors;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Domain.Models;

public class MessageBodyShould
{
    [Theory]
    [InlineData("I need a web", "I need a web")]
    [InlineData("  Hello\nthere  ", "Hello\nthere")]
    public void BeCreated(string given, string expected)
    {
        MessageBody.Create(given)
            .Match(
                body => body.ToString().ShouldBe(expected),
                error => error.ShouldBeNull()
            );
    }

    [Fact]
    public void AllowUpTo1000Characters()
    {
        MessageBody.Create(new string('a', 1000))
            .Match(
                body => body.ToString().Length.ShouldBe(1000),
                error => error.ShouldBeNull()
            );
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void NotAllowEmptyValue(string given)
    {
        MessageBody.Create(given)
            .Match(
                body => body.ShouldBeNull(),
                error => error.ShouldBeOfType<ValidationError>()
                    .Message.ShouldBe("The message cannot be empty")
            );
    }

    [Fact]
    public void NotAllowMoreThan1000Characters()
    {
        MessageBody.Create(new string('a', 1001))
            .Match(
                body => body.ShouldBeNull(),
                error => error.ShouldBeOfType<ValidationError>()
                    .Message.ShouldBe("The message cannot be longer than 1000 characters")
            );
    }
}
