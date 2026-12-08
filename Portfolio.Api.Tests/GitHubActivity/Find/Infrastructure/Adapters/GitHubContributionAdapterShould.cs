using System.Net;
using System.Text;
using NSubstitute;
using Portfolio.Api.GitHubActivity.Find.Infrastructure.Adapters;
using Portfolio.Api.GitHubActivity.Find.Infrastructure.Options;
using Portfolio.Api.Shared.Domain.Errors;
using Portfolio.Api.Tests.Shared.Infrastructure;
using Shouldly;

namespace Portfolio.Api.Tests.GitHubActivity.Find.Infrastructure.Adapters;

public class GitHubContributionAdapterShould
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private readonly GitHubActivityOptions _options = new()
    {
        Username = "someone",
        Token = "ghp_token",
        Endpoint = "https://api.github.test/graphql",
        UserAgent = "Portfolio.Api.Tests",
        Months = 6
    };

    [Fact]
    public async Task FindTheContributionsOfTheLastMonthsDayByDay()
    {
        var handler = new StubHttpMessageHandler((_, _) => Json("""
            {"data":{"user":{"contributionsCollection":{"contributionCalendar":{"weeks":[
              {"contributionDays":[{"date":"2026-12-06","contributionCount":0},{"date":"2026-12-07","contributionCount":2}]},
              {"contributionDays":[{"date":"2026-12-08","contributionCount":5}]}
            ]}}}}}
            """));
        var adapter = CreateAdapter(handler, _options);

        var result = await adapter.FindContributions();

        result.Match(
            days =>
            {
                days.Select(day => (day.GetDate(), day.GetCount()))
                    .ShouldBe([("2026-12-06", 0), ("2026-12-07", 2), ("2026-12-08", 5)]);
                var (request, body) = handler.Requests.Single();
                request.RequestUri!.ToString().ShouldBe(_options.Endpoint);
                request.Headers.Authorization!.ToString().ShouldBe("Bearer ghp_token");
                request.Headers.UserAgent.ToString().ShouldBe(_options.UserAgent);
                body.ShouldContain("\"login\":\"someone\"");
                body.ShouldContain("2026-06-08");
            },
            error => error.ShouldBeNull()
        );
    }

    [Fact]
    public async Task FailWhenTheTokenIsNotConfigured()
    {
        var handler = new StubHttpMessageHandler((_, _) => Json("{}"));
        var adapter = CreateAdapter(handler, _options with { Token = " " });

        var result = await adapter.FindContributions();

        result.Match(
            days => days.ShouldBeNull(),
            error =>
            {
                error.ShouldBeOfType<ServiceUnavailableError>();
                handler.Requests.ShouldBeEmpty();
            }
        );
    }

    [Theory]
    [InlineData("""{"errors":[{"message":"Bad credentials"}]}""")]
    [InlineData("""{"data":{"user":null}}""")]
    public async Task FailWhenGitHubDoesNotAnswerWithTheActivity(string answer)
    {
        var adapter = CreateAdapter(new StubHttpMessageHandler((_, _) => Json(answer)), _options);

        var result = await adapter.FindContributions();

        result.Match(
            days => days.ShouldBeNull(),
            error => error.ShouldBeOfType<ServiceUnavailableError>()
        );
    }

    [Fact]
    public async Task FailWhenGitHubIsUnavailable()
    {
        var handler = new StubHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.BadGateway));
        var adapter = CreateAdapter(handler, _options);

        var result = await adapter.FindContributions();

        result.Match(
            days => days.ShouldBeNull(),
            error => error.ShouldBeOfType<ServiceUnavailableError>()
        );
    }

    private static GitHubContributionAdapter CreateAdapter(StubHttpMessageHandler handler, GitHubActivityOptions options)
    {
        var httpClientFactory = Substitute.For<IHttpClientFactory>();
        httpClientFactory.CreateClient(GitHubContributionAdapter.ClientName).Returns(_ => new HttpClient(handler));

        return new GitHubContributionAdapter(httpClientFactory, options, new FixedTimeProvider(Now));
    }

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
}
