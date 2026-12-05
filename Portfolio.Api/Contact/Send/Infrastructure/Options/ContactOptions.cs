using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Portfolio.Api.Contact.Send.Infrastructure.Options;

public record ContactOptions
{
    public const string SectionName = "Contact";

    [Required]
    public string Sender { get; init; } = string.Empty;

    [Required]
    public string Recipient { get; init; } = string.Empty;

    [ValidateObjectMembers]
    public SmtpOptions Smtp { get; init; } = new();

    [ValidateObjectMembers]
    public RetryOptions Retry { get; init; } = new();
}
