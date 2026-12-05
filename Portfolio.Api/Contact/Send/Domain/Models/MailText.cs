using LanguageExt;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Domain.Models;

public class MailText
{
    private readonly string _value;

    private MailText(string value)
    {
        _value = value;
    }

    public static Either<DomainError, MailText> Create(string senderEmail, string body)
    {
        var isEmpty = string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(body);
        if (isEmpty)
        {
            return new ValidationError("The text needs who writes and what is said");
        }

        return new MailText($"From: {senderEmail}\n\n{body}");
    }

    public override string ToString() => _value;
}
