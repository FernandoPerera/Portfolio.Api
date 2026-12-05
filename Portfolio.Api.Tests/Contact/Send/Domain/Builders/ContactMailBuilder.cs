using Portfolio.Api.Contact.Send.Domain.Models;

namespace Portfolio.Api.Tests.Contact.Send.Domain.Builders;

public static class ContactMailBuilder
{
    public static ContactMail Build(string email = "ada@example.com", string body = "I need a web") =>
        ContactMail.Create(ContactMessageBuilder.Build(email, body), "web@portfolio.test", "owner@portfolio.test")
            .IfLeft(error => throw new InvalidOperationException(error.Message));
}
