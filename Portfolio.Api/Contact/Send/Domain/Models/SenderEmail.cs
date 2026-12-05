using System.Text.RegularExpressions;
using LanguageExt;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Contact.Send.Domain.Models;

public class SenderEmail
{
    private const int MaxLength = 254;
    private const string Format = @"^[^\s@]+@[^\s@.]+(\.[^\s@.]+)+\z";
    private readonly string _email;

    private SenderEmail(string email)
    {
        _email = email;
    }

    public static Either<DomainError, SenderEmail> Create(string email)
    {
        var trimmed = email?.Trim() ?? string.Empty;
        var isNotAnAddress = trimmed.Length > MaxLength || !Regex.IsMatch(trimmed, Format);
        if (isNotAnAddress)
        {
            return new ValidationError("The email must be an address such as name@domain.com");
        }

        return new SenderEmail(trimmed);
    }

    public override string ToString() => _email;

}
