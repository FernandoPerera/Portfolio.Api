using NSubstitute;
using Portfolio.Api.GitHubActivity.Find.Application.UseCases;
using Portfolio.Api.GitHubActivity.Find.Domain.Models;
using Portfolio.Api.GitHubActivity.Find.Domain.Ports;
using Portfolio.Api.Tests.GitHubActivity.Find.Domain.Builders;
using Shouldly;

namespace Portfolio.Api.Tests.GitHubActivity.Find.Application.UseCases;

public class ContributionFinderShould
{
    [Fact]
    public async Task FindTheContributions()
    {
        var days = new List<ContributionDay>
        {
            ContributionDayBuilder.Build("2026-12-07", 0),
            ContributionDayBuilder.Build("2026-12-08", 4)
        };
        var port = Substitute.For<IContributionFinder>();
        port.FindContributions().Returns(days);

        var result = await new ContributionFinder(port).Execute();

        result.Match(
            found => found.ShouldBe(days),
            error => error.ShouldBeNull()
        );
    }
}
