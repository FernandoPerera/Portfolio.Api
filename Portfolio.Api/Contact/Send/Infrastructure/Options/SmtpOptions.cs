using System.ComponentModel.DataAnnotations;

namespace Portfolio.Api.Contact.Send.Infrastructure.Options;

public record SmtpOptions
{
    [Required]
    public string Host { get; init; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; init; } = 587;

    public string Username { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    [EnumDataType(typeof(SmtpSecurity))]
    public SmtpSecurity Security { get; init; } = SmtpSecurity.StartTls;
}
