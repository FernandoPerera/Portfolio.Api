namespace Portfolio.Api.Auth.Shared.Infrastructure.Options;

public record RefreshCookieOptions
{
    public bool Secure { get; init; } = true;
}
