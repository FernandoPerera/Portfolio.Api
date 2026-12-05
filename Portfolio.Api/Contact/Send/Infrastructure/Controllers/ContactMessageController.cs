using LanguageExt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Portfolio.Api.Contact.Send.Application.Dtos;
using Portfolio.Api.Contact.Send.Application.UseCases;
using Portfolio.Api.Contact.Send.Infrastructure.Dtos;
using Portfolio.Api.Shared.Infrastructure.Extensions;
using Portfolio.Api.Shared.Infrastructure.Ports;

namespace Portfolio.Api.Contact.Send.Infrastructure.Controllers;

[ApiController]
[AllowAnonymous]
[EnableRateLimiting(RateLimitingExtensions.ContactPolicy)]
[Route("v1/contact")]
[Tags("Contact")]
public class ContactMessageController(
    ContactMessageSubmitter submitter,
    IErrorResponseMapper errorResponseMapper
) : ControllerBase
{
    /// <summary>
    /// Sends a message to the owner.
    /// </summary>
    /// <remarks>
    /// The message is accepted and mailed to the owner afterwards, so a success does not mean that the
    /// mail has already arrived. The owner answers to the email given. Nothing of it is stored.
    /// </remarks>
    /// <param name="request">The email to answer to, up to 254 characters, and the message, from 1 to 1000.</param>
    /// <response code="202">The message is accepted.</response>
    /// <response code="400">The email or the message is not valid.</response>
    /// <response code="429">Too many messages from the same address. Wait for the number of seconds in the `Retry-After` header and try again.</response>
    /// <response code="503">The message cannot be accepted right now.</response>
    [HttpPost]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult> Send(SendContactMessageRequest request)
    {
        return await (
            from _ in submitter.Execute(new ContactMessageInfo(request.Email, request.Message)).ToAsync()
            select Unit.Default
        ).Match(
            _ => Accepted(),
            error => errorResponseMapper.ToActionResult(this, error)
        );
    }
}
