using Portfolio.Api.Contact.Send.Domain.Models;

namespace Portfolio.Api.Tests.Contact.Send.Domain.Builders;

public static class ContactMessageBuilder
{
    public static ContactMessage Build(string email = "ada@example.com", string body = "I need a web") =>
        ContactMessage.Create(email, body)
            .IfLeft(error => throw new InvalidOperationException(error.Message));
}
