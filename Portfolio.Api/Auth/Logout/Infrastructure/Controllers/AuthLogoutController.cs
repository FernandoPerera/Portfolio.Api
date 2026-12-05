using LanguageExt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Portfolio.Api.Auth.Logout.Application.Dtos;
using Portfolio.Api.Auth.Logout.Application.UseCases;
using Portfolio.Api.Auth.Shared.Infrastructure.Ports;
using Portfolio.Api.Shared.Domain.Errors;
using Portfolio.Api.Shared.Infrastructure.Extensions;
using Portfolio.Api.Shared.Infrastructure.Ports;

namespace Portfolio.Api.Auth.Logout.Infrastructure.Controllers;

[ApiController]
[AllowAnonymous]
[EnableRateLimiting(RateLimitingExtensions.AuthPolicy)]
[Route("v1/auth/logout")]
[Tags("Auth")]
public class AuthLogoutController(
    SessionCloser closer,
    IRefreshTokenCookie refreshTokenCookie,
    IErrorResponseMapper errorResponseMapper
) : ControllerBase
{
    /// <summary>
    /// Closes the session of the owner.
    /// </summary>
    /// <remarks>
    /// Takes the refresh token from its cookie and removes the cookie. Every refresh token of the owner stops
    /// working, so nobody can renew the session with a copy of them and the owner must sign in with GitHub
    /// again. It works even when the access token has already expired. Closing without a cookie, with an
    /// unknown token or a session that is already closed also succeeds. The access token already issued keeps
    /// working until it expires. The browser has to send credentials with the request.
    /// </remarks>
    /// <response code="204">The session is closed, or there was no session to close.</response>
    /// <response code="429">Too many requests from the same address. Wait for the number of seconds in the `Retry-After` header and try again.</response>
    /// <response code="503">The session cannot be closed right now. The cookie is kept to try again.</response>
    [HttpPost]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult> Logout()
    {
        var logout = await refreshTokenCookie.Read(Request).Match(
            token => closer.Execute(new LogoutInfo(token)),
            () => Task.FromResult<Either<DomainError, Unit>>(Unit.Default)
        );

        return logout.Match<ActionResult>(
            _ =>
            {
                refreshTokenCookie.Clear(Response);
                return NoContent();
            },
            error => errorResponseMapper.ToActionResult(this, error)
        );
    }
}
