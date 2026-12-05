using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Shared.Domain.Errors;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Domain.Models;

public class EmailAddressShould
{
    [Theory]
    [InlineData("ada@example.com", "ada@example.com")]
    [InlineData("  ada@example.com  ", "ada@example.com")]
    [InlineData("ada.lovelace+web@mail.example.co.uk", "ada.lovelace+web@mail.example.co.uk")]
    public void BeCreated(string given, string expected)
    {
        EmailAddress.Create(given)
            .Match(
                email => email.ToString().ShouldBe(expected),
                error => error.ShouldBeNull()
            );
    }

    [Theory]
    [InlineData("")]
    [InlineData("ada.example.com")]
    [InlineData("ada@@example.com")]
    [InlineData("ada@example")]
    [InlineData("ada@example.")]
    [InlineData("ada lovelace@example.com")]
    [InlineData("ada@example.com\r\nBcc: other@example.com")]
    public void NotAllowAnythingButAnAddress(string given)
    {
        EmailAddress.Create(given)
            .Match(
                email => email.ShouldBeNull(),
                error => error.ShouldBeOfType<ValidationError>()
                    .Message.ShouldBe("The email must be an address such as name@domain.com")
            );
    }

    [Fact]
    public void NotAllowMoreThan254Characters()
    {
        EmailAddress.Create($"{new string('a', 243)}@example.com")
            .Match(
                email => email.ShouldBeNull(),
                error => error.ShouldBeOfType<ValidationError>()
            );
    }
}
