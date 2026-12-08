using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using Portfolio.Api.GitHubActivity.Find.Application.UseCases;
using Portfolio.Api.GitHubActivity.Find.Domain.Models;
using Portfolio.Api.GitHubActivity.Find.Domain.Ports;
using Portfolio.Api.GitHubActivity.Find.Infrastructure.Controllers;
using Portfolio.Api.GitHubActivity.Find.Infrastructure.Dtos;
using Portfolio.Api.Shared.Domain.Errors;
using Portfolio.Api.Tests.GitHubActivity.Find.Domain.Builders;
using Portfolio.Api.Tests.Shared.Infrastructure.Builders;
using Shouldly;

namespace Portfolio.Api.Tests.GitHubActivity.Find.Infrastructure.Controllers;

public class ContributionFinderControllerShould
{
    private readonly IContributionFinder _port = Substitute.For<IContributionFinder>();
    private readonly ContributionFinderController _controller;

    public ContributionFinderControllerShould()
    {
        _controller = new ContributionFinderController(new ContributionFinder(_port), ProblemDetailsMapperBuilder.Build());
    }

    [Fact]
    public async Task FindTheContributionsDayByDay()
    {
        _port.FindContributions().Returns(new List<ContributionDay>
        {
            ContributionDayBuilder.Build("2026-12-07", 0),
            ContributionDayBuilder.Build("2026-12-08", 4)
        });

        var actionResult = await _controller.Find();

        actionResult.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeEquivalentTo(new List<ContributionDayResponse>
        {
            new("2026-12-07", 0),
            new("2026-12-08", 4)
        });
    }

    [Fact]
    public async Task NotFindTheContributionsWhenGitHubIsUnavailable()
    {
        _port.FindContributions().Returns(new ServiceUnavailableError("GitHub down"));

        var actionResult = await _controller.Find();

        actionResult.Result.ShouldBeOfType<ObjectResult>().StatusCode.ShouldBe(StatusCodes.Status503ServiceUnavailable);
    }
}
