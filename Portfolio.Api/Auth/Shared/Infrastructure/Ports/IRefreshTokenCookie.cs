using LanguageExt;
using Portfolio.Api.Auth.Shared.Domain.Models;

namespace Portfolio.Api.Auth.Shared.Infrastructure.Ports;

public interface IRefreshTokenCookie
{
    void Write(HttpResponse response, RefreshToken refreshToken);

    Option<string> Read(HttpRequest request);

    void Clear(HttpResponse response);
}
