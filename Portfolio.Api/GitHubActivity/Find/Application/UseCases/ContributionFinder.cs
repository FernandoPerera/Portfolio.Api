using LanguageExt;
using Portfolio.Api.GitHubActivity.Find.Domain.Models;
using Portfolio.Api.GitHubActivity.Find.Domain.Ports;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.GitHubActivity.Find.Application.UseCases;

public class ContributionFinder(IContributionFinder finder)
{
    public async Task<Either<DomainError, List<ContributionDay>>> Execute()
    {
        return await (
            from days in finder.FindContributions().ToAsync()
            select days
        );
    }
}
