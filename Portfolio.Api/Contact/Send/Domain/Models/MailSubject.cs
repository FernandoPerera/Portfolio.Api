using LanguageExt;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Domain.Models;

public class MailSubject
{
    private readonly string _value;

    private MailSubject(string value)
    {
        _value = value;
    }

    public static Either<DomainError, MailSubject> Create(string subject)
    {
        var isEmpty = string.IsNullOrWhiteSpace(subject);
        if (isEmpty)
        {
            return new ValidationError("The subject cannot be empty");
        }

        return new MailSubject(subject.Trim());
    }

    public override string ToString() => _value;
}
