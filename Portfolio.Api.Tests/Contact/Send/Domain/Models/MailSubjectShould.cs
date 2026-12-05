using Portfolio.Api.Contact.Send.Domain.Models;
using Portfolio.Api.Shared.Domain.Errors;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Domain.Models;

public class MailSubjectShould
{
    [Fact]
    public void BeCreated()
    {
        MailSubject.Create("  Hello  ")
            .Match(
                subject => subject.ToString().ShouldBe("Hello"),
                error => error.ShouldBeNull()
            );
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void NotAllowEmptyValue(string given)
    {
        MailSubject.Create(given)
            .Match(
                subject => subject.ShouldBeNull(),
                error => error.ShouldBeOfType<ValidationError>()
                    .Message.ShouldBe("The subject cannot be empty")
            );
    }
}
