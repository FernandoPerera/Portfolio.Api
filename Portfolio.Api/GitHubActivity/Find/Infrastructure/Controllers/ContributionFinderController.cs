using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Portfolio.Api.GitHubActivity.Find.Application.UseCases;
using Portfolio.Api.GitHubActivity.Find.Infrastructure.Dtos;
using Portfolio.Api.Shared.Infrastructure.Extensions;
using Portfolio.Api.Shared.Infrastructure.Ports;

namespace Portfolio.Api.GitHubActivity.Find.Infrastructure.Controllers;

[ApiController]
[AllowAnonymous]
[EnableRateLimiting(RateLimitingExtensions.PublicPolicy)]
[Route("v1/github/activity")]
[Tags("GitHub activity")]
public class ContributionFinderController(
    ContributionFinder finder,
    IErrorResponseMapper errorResponseMapper
) : ControllerBase
{
    /// <summary>
    /// Lists the contributions of the owner on GitHub, day by day.
    /// </summary>
    /// <remarks>
    /// Returns the number of contributions of every day of the last months, as the calendar of the GitHub
    /// profile shows them. GitHub is asked at most once per hour: the answer is kept in memory.
    /// </remarks>
    /// <response code="200">One entry per day, from the oldest to the newest.</response>
    /// <response code="429">Too many requests from the same address. Wait for the number of seconds in the `Retry-After` header and try again.</response>
    /// <response code="503">GitHub cannot be reached, or the token to ask it is not configured.</response>
    [HttpGet]
    [Produces("application/json")]
    [ProducesResponseType<List<ContributionDayResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<List<ContributionDayResponse>>> Find()
    {
        return await (
            from days in finder.Execute().ToAsync()
            select days.Select(ContributionDayResponse.From).ToList()
        ).Match<ActionResult<List<ContributionDayResponse>>>(
            days => Ok(days),
            error => errorResponseMapper.ToActionResult(this, error)
        );
    }
}
