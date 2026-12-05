using LanguageExt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Portfolio.Api.Auth.Refresh.Application.Dtos;
using Portfolio.Api.Auth.Refresh.Application.UseCases;
using Portfolio.Api.Auth.Shared.Domain.Models;
using Portfolio.Api.Auth.Shared.Infrastructure.Dtos;
using Portfolio.Api.Auth.Shared.Infrastructure.Options;
using Portfolio.Api.Auth.Shared.Infrastructure.Ports;
using Portfolio.Api.Shared.Domain.Errors;
using Portfolio.Api.Shared.Infrastructure.Extensions;
using Portfolio.Api.Shared.Infrastructure.Ports;

namespace Portfolio.Api.Auth.Refresh.Infrastructure.Controllers;

[ApiController]
[AllowAnonymous]
[EnableRateLimiting(RateLimitingExtensions.AuthPolicy)]
[Route("v1/auth/refresh")]
[Tags("Auth")]
public class AuthRefreshController(
    TokenRefresher refresher,
    IRefreshTokenCookie refreshTokenCookie,
    JwtOptions jwtOptions,
    IErrorResponseMapper errorResponseMapper
) : ControllerBase
{
    /// <summary>
    /// Renews the session without signing in again.
    /// </summary>
    /// <remarks>
    /// Takes the refresh token from its cookie, answers a new access token and replaces the cookie with a
    /// new refresh token. Each refresh token works only once, so the old one stops working. If a token that
    /// was already used comes back, the API assumes it was copied, closes the whole session and the owner
    /// must sign in with GitHub again. The browser has to send credentials with the request.
    /// </remarks>
    /// <response code="200">A new access token and the seconds it lasts. The cookie holds the new refresh token.</response>
    /// <response code="401">There is no cookie, or its token is unknown, has expired or was already used. In the last case the whole session is closed.</response>
    /// <response code="429">Too many requests from the same address. Wait for the number of seconds in the `Retry-After` header and try again.</response>
    /// <response code="503">The session cannot be renewed right now.</response>
    [HttpPost]
    [Produces("application/json")]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<AccessTokenResponse>> Refresh()
    {
        var refresh = await refreshTokenCookie.Read(Request).Match(
            token => refresher.Execute(new RefreshInfo(token)),
            () => Task.FromResult<Either<DomainError, AuthTokens>>(new UnauthorizedError("There is no session to renew"))
        );

        return refresh.Match<ActionResult<AccessTokenResponse>>(
            Answer,
            error => errorResponseMapper.ToActionResult(this, error)
        );
    }

    private ActionResult<AccessTokenResponse> Answer(AuthTokens tokens)
    {
        refreshTokenCookie.Write(Response, tokens.GetRefreshTokenModel());
        return Ok(new AccessTokenResponse(tokens.GetAccessToken(), jwtOptions.AccessTokenMinutes * 60));
    }
}
