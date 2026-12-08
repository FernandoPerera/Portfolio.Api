using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Portfolio.Api.GitHubActivity.Find.Application.UseCases;
using Portfolio.Api.GitHubActivity.Find.Domain.Ports;
using Portfolio.Api.GitHubActivity.Find.Infrastructure.Adapters;
using Portfolio.Api.GitHubActivity.Find.Infrastructure.Options;

namespace Portfolio.Api.GitHubActivity.Find.Infrastructure.Extensions;

public static class ContributionFindExtensions
{
    public static void AddContributionFind(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GitHubActivityOptions>()
            .Bind(configuration.GetSection(GitHubActivityOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<GitHubActivityOptions>>().Value);
        services.AddMemoryCache();
        services.AddHttpClient(GitHubContributionAdapter.ClientName);
        services.AddSingleton<GitHubContributionAdapter>();
        services.AddSingleton<IContributionFinder>(provider => new CachedContributionFinder(
            provider.GetRequiredService<GitHubContributionAdapter>(),
            provider.GetRequiredService<IMemoryCache>(),
            provider.GetRequiredService<GitHubActivityOptions>()
        ));
        services.AddScoped<ContributionFinder>();
    }
}
