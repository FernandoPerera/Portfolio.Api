using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Api.Contact.Send.Application.UseCases;
using Portfolio.Api.Contact.Send.Infrastructure.Adapters;
using Portfolio.Api.Contact.Send.Infrastructure.Controllers;
using Portfolio.Api.Contact.Send.Infrastructure.Dtos;
using Portfolio.Api.Contact.Send.Infrastructure.Queues;
using Portfolio.Api.Tests.Shared.Infrastructure.Builders;
using Shouldly;

namespace Portfolio.Api.Tests.Contact.Send.Infrastructure.Controllers;

public class ContactMessageControllerShould
{
    private readonly ContactMessageQueue _queue = new();
    private readonly ContactMessageController _controller;

    public ContactMessageControllerShould()
    {
        _controller = new ContactMessageController(
            new ContactMessageSubmitter(new ChannelContactMessagePublisher(_queue)),
            ProblemDetailsMapperBuilder.Build()
        )
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    [Fact]
    public async Task AcceptAMessageToBeDelivered()
    {
        var response = await _controller.Send(new SendContactMessageRequest("ada@example.com", "I need a web"));

        response.ShouldBeOfType<AcceptedResult>();
        _queue.CountPending().ShouldBe(1);
    }

    [Theory]
    [InlineData("ada", "I need a web")]
    [InlineData("ada@example.com", "")]
    public async Task RejectAWrongMessage(string email, string message)
    {
        var response = await _controller.Send(new SendContactMessageRequest(email, message));

        response.ShouldBeOfType<ObjectResult>().StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        _queue.CountPending().ShouldBe(0);
    }
}
