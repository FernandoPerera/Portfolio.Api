using LanguageExt;
using Microsoft.Extensions.Caching.Memory;
using Portfolio.Api.GitHubActivity.Find.Domain.Models;
using Portfolio.Api.GitHubActivity.Find.Domain.Ports;
using Portfolio.Api.GitHubActivity.Find.Infrastructure.Options;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.GitHubActivity.Find.Infrastructure.Adapters;

public class CachedContributionFinder(
    IContributionFinder finder,
    IMemoryCache cache,
    GitHubActivityOptions options
) : IContributionFinder
{
    private const string Key = "github-activity";

    public async Task<Either<DomainError, List<ContributionDay>>> FindContributions()
    {
        if (cache.TryGetValue(Key, out List<ContributionDay>? cached) && cached is not null)
        {
            return cached;
        }

        var result = await finder.FindContributions();
        result.IfRight(days => cache.Set(Key, days, TimeSpan.FromMinutes(options.CacheMinutes)));

        return result;
    }
}
