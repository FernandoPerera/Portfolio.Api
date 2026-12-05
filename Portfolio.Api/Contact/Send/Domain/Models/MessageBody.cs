using LanguageExt;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Domain.Models;

public class MessageBody
{
    private const int MaxLength = 1000;
    private readonly string _body;

    private MessageBody(string body)
    {
        _body = body;
    }

    public static Either<DomainError, MessageBody> Create(string body)
    {
        var trimmed = body?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return new ValidationError("The message cannot be empty");
        }

        if (trimmed.Length > MaxLength)
        {
            return new ValidationError($"The message cannot be longer than {MaxLength} characters");
        }

        return new MessageBody(trimmed);
    }

    public override string ToString() => _body;
}
