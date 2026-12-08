using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LanguageExt;
using Portfolio.Api.GitHubActivity.Find.Domain.Models;
using Portfolio.Api.GitHubActivity.Find.Domain.Ports;
using Portfolio.Api.GitHubActivity.Find.Infrastructure.Options;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.GitHubActivity.Find.Infrastructure.Adapters;

public class GitHubContributionAdapter(
    IHttpClientFactory httpClientFactory,
    GitHubActivityOptions options,
    TimeProvider timeProvider
) : IContributionFinder
{
    public const string ClientName = "github-activity";

    private const string Query = """
        query($login: String!, $from: DateTime!, $to: DateTime!) {
          user(login: $login) {
            contributionsCollection(from: $from, to: $to) {
              contributionCalendar { weeks { contributionDays { date contributionCount } } }
            }
          }
        }
        """;

    public async Task<Either<DomainError, List<ContributionDay>>> FindContributions()
    {
        if (string.IsNullOrWhiteSpace(options.Token))
        {
            return new ServiceUnavailableError("The GitHub token for the activity is not configured");
        }

        try
        {
            var now = timeProvider.GetUtcNow();
            using var request = new HttpRequestMessage(HttpMethod.Post, options.Endpoint)
            {
                Content = JsonContent.Create(new
                {
                    query = Query,
                    variables = new { login = options.Username, from = now.AddMonths(-options.Months), to = now }
                })
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Token);
            request.Headers.UserAgent.ParseAdd(options.UserAgent);

            using var httpClient = httpClientFactory.CreateClient(ClientName);
            using var response = await httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

            return ReadDays(body.RootElement);
        }
        catch (Exception error)
        {
            return new ServiceUnavailableError("GitHub is unavailable, error: " + error.Message, error);
        }
    }

    private static Either<DomainError, List<ContributionDay>> ReadDays(JsonElement root)
    {
        if (root.TryGetProperty("errors", out _)
            || !root.TryGetProperty("data", out var data)
            || data.GetProperty("user").ValueKind != JsonValueKind.Object)
        {
            return new ServiceUnavailableError("GitHub did not answer with the activity of the user");
        }

        return data.GetProperty("user")
            .GetProperty("contributionsCollection")
            .GetProperty("contributionCalendar")
            .GetProperty("weeks")
            .EnumerateArray()
            .SelectMany(week => week.GetProperty("contributionDays").EnumerateArray())
            .Select(day => ContributionDay.CreateUnsafe(
                day.GetProperty("date").GetString() ?? string.Empty,
                day.GetProperty("contributionCount").GetInt32()
            ))
            .Sequence()
            .Map(days => days.ToList())
            .MapLeft(error => (DomainError)error);
    }
}
