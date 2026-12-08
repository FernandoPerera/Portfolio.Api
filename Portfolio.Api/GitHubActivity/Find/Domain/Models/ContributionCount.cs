using LanguageExt;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.GitHubActivity.Find.Domain.Models;

public class ContributionCount
{
    private readonly int _count;

    private ContributionCount(int count)
    {
        _count = count;
    }

    public static Either<DomainError, ContributionCount> CreateUnsafe(int count) =>
        count < 0
            ? new ValidationError("The contributions of a day cannot be negative")
            : new ContributionCount(count);

    public int ToInt() => _count;
}
