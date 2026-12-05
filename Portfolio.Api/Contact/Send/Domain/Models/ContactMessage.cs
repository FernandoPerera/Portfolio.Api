using LanguageExt;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Domain.Models;

public class ContactMessage
{
    private readonly EmailAddress _email;
    private readonly MessageBody _body;

    private ContactMessage(EmailAddress email, MessageBody body)
    {
        _email = email;
        _body = body;
    }

    public static Either<DomainError, ContactMessage> Create(string givenEmail, string givenBody) =>
        from email in EmailAddress.Create(givenEmail)
        from body in MessageBody.Create(givenBody)
        select new ContactMessage(email, body);

    public string GetEmail() => _email.ToString();

    public string GetBody() => _body.ToString();
}
