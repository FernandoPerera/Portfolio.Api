using System.Text.RegularExpressions;
using LanguageExt;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Domain.Models;

public class EmailAddress
{
    private const int MaxLength = 254;
    private const string Format = @"^[^\s@]+@[^\s@.]+(\.[^\s@.]+)+\z";
    private readonly string _email;

    private EmailAddress(string email)
    {
        _email = email;
    }

    public static Either<DomainError, EmailAddress> Create(string email)
    {
        var trimmed = email?.Trim() ?? string.Empty;
        var isNotAnAddress = trimmed.Length > MaxLength || !Regex.IsMatch(trimmed, Format);
        if (isNotAnAddress)
        {
            return new ValidationError("The email must be an address such as name@domain.com");
        }

        return new EmailAddress(trimmed);
    }

    public override string ToString() => _email;

}
