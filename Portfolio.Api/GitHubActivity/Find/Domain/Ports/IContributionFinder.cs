using LanguageExt;
using Portfolio.Api.GitHubActivity.Find.Domain.Models;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.GitHubActivity.Find.Domain.Ports;

public interface IContributionFinder
{
    Task<Either<DomainError, List<ContributionDay>>> FindContributions();
}
