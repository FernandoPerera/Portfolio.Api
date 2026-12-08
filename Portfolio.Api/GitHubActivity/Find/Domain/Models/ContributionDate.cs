using System.Globalization;
using LanguageExt;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.GitHubActivity.Find.Domain.Models;

public class ContributionDate
{
    private const string Format = "yyyy-MM-dd";

    private readonly DateOnly _date;

    private ContributionDate(DateOnly date)
    {
        _date = date;
    }

    public static Either<DomainError, ContributionDate> CreateUnsafe(string date) =>
        DateOnly.TryParseExact(date, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? new ContributionDate(parsed)
            : new ValidationError($"The date of a contribution must have the format {Format}");

    public override string ToString() => _date.ToString(Format, CultureInfo.InvariantCulture);
}
