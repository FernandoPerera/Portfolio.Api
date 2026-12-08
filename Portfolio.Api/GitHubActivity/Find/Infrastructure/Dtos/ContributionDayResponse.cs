using System.Text.Json.Serialization;
using Portfolio.Api.GitHubActivity.Find.Domain.Models;

namespace Portfolio.Api.GitHubActivity.Find.Infrastructure.Dtos;

public record ContributionDayResponse(
    [property: JsonPropertyName("date")] string Date,
    [property: JsonPropertyName("count")] int Count
)
{
    public static ContributionDayResponse From(ContributionDay day) => new(day.GetDate(), day.GetCount());
}
