using Portfolio.Api.GitHubActivity.Find.Domain.Models;

namespace Portfolio.Api.Tests.GitHubActivity.Find.Domain.Builders;

public static class ContributionDayBuilder
{
    public static ContributionDay Build(string date = "2026-12-08", int count = 3)
    {
        return ContributionDay.CreateUnsafe(date, count)
            .IfLeft(error => throw new InvalidOperationException($"Error building {nameof(ContributionDay)} in tests: {error}"));
    }
}
