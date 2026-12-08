using Microsoft.Extensions.Caching.Memory;
using NSubstitute;
using Portfolio.Api.GitHubActivity.Find.Domain.Models;
using Portfolio.Api.GitHubActivity.Find.Domain.Ports;
using Portfolio.Api.GitHubActivity.Find.Infrastructure.Adapters;
using Portfolio.Api.GitHubActivity.Find.Infrastructure.Options;
using Portfolio.Api.Shared.Domain.Errors;
using Portfolio.Api.Tests.GitHubActivity.Find.Domain.Builders;
using Shouldly;

namespace Portfolio.Api.Tests.GitHubActivity.Find.Infrastructure.Adapters;

public class CachedContributionFinderShould
{
    private readonly IContributionFinder _finder = Substitute.For<IContributionFinder>();
    private readonly CachedContributionFinder _cached;

    public CachedContributionFinderShould()
    {
        _cached = new CachedContributionFinder(_finder, new MemoryCache(new MemoryCacheOptions()), new GitHubActivityOptions());
    }

    [Fact]
    public async Task AskGitHubOnlyOnceWhileTheAnswerIsKept()
    {
        var days = new List<ContributionDay> { ContributionDayBuilder.Build() };
        _finder.FindContributions().Returns(days);

        await _cached.FindContributions();
        var result = await _cached.FindContributions();

        result.Match(
            found =>
            {
                found.ShouldBe(days);
                _finder.Received(1).FindContributions();
            },
            error => error.ShouldBeNull()
        );
    }

    [Fact]
    public async Task AskAgainAfterAFailure()
    {
        _finder.FindContributions().Returns(new ServiceUnavailableError("GitHub is down"));

        await _cached.FindContributions();
        await _cached.FindContributions();

        await _finder.Received(2).FindContributions();
    }
}
