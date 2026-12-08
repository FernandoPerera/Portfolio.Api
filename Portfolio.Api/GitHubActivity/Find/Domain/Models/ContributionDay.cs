using LanguageExt;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.GitHubActivity.Find.Domain.Models;

public class ContributionDay
{
    private readonly ContributionDate _date;
    private readonly ContributionCount _count;

    private ContributionDay(ContributionDate date, ContributionCount count)
    {
        _date = date;
        _count = count;
    }

    public static Either<DomainError, ContributionDay> CreateUnsafe(string givenDate, int givenCount) =>
        from date in ContributionDate.CreateUnsafe(givenDate)
        from count in ContributionCount.CreateUnsafe(givenCount)
        select new ContributionDay(date, count);

    public string GetDate() => _date.ToString();

    public int GetCount() => _count.ToInt();
}
