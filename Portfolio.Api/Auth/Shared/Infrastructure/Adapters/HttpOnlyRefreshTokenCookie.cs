using LanguageExt;
using Portfolio.Api.Auth.Shared.Domain.Models;
using Portfolio.Api.Auth.Shared.Infrastructure.Options;
using Portfolio.Api.Auth.Shared.Infrastructure.Ports;

namespace Portfolio.Api.Auth.Shared.Infrastructure.Adapters;

public class HttpOnlyRefreshTokenCookie(
    RefreshCookieOptions cookieOptions,
    JwtOptions jwtOptions
) : IRefreshTokenCookie
{
    public const string Name = "refresh_token";
    public const string Path = "/v1/auth";

    public void Write(HttpResponse response, RefreshToken refreshToken)
    {
        var options = BuildOptions();
        options.MaxAge = TimeSpan.FromDays(jwtOptions.RefreshTokenDays);
        response.Cookies.Append(Name, refreshToken.ToString(), options);
    }

    public Option<string> Read(HttpRequest request)
    {
        var value = request.Cookies[Name];
        return string.IsNullOrWhiteSpace(value) ? Option<string>.None : Option<string>.Some(value);
    }

    public void Clear(HttpResponse response) => response.Cookies.Delete(Name, BuildOptions());

    private CookieOptions BuildOptions() => new()
    {
        HttpOnly = true,
        Secure = cookieOptions.Secure,
        SameSite = SameSiteMode.Strict,
        Path = Path
    };
}
