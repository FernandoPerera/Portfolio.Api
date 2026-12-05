using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Portfolio.Api.Auth.Refresh.Application.UseCases;
using Portfolio.Api.Auth.Refresh.Infrastructure.Controllers;
using Portfolio.Api.Auth.Shared.Infrastructure.Adapters;
using Portfolio.Api.Auth.Shared.Infrastructure.Dtos;
using Portfolio.Api.Auth.Shared.Infrastructure.Options;
using Portfolio.Api.Shared.Infrastructure.Adapters;
using Portfolio.Api.Shared.Infrastructure.Data;
using Portfolio.Api.Tests.Auth.Shared.Domain.Builders;
using Portfolio.Api.Tests.Auth.Shared.Infrastructure.Builders;
using Portfolio.Api.Tests.Shared.Infrastructure.Builders;
using Portfolio.Api.Tests.Shared.Infrastructure;
using Shouldly;

namespace Portfolio.Api.Tests.Auth.Refresh.Infrastructure.Controllers;

public class AuthRefreshControllerShould
{
    private static readonly DateTimeOffset Now = new(2026, 1, 2, 10, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _appDbContext;
    private readonly AuthRefreshController _controller;

    public AuthRefreshControllerShould()
    {
        var options = PostgresTestDatabase.CreateOptions();
        var jwtOptions = new JwtOptions
        {
            Issuer = "portfolio-api",
            Audience = "portfolio-clients",
            SigningKey = "a-signing-key-with-at-least-32-bytes!"
        };
        var timeProvider = new FixedTimeProvider(Now);

        _appDbContext = new AppDbContext(options);
        var hasher = new Sha256RefreshTokenHasher();
        var refresher = new TokenRefresher(
            hasher,
            new EntityFrameworkRefreshTokenFinderAdapter(_appDbContext),
            new EntityFrameworkRefreshTokenConsumerAdapter(_appDbContext),
            new EntityFrameworkRefreshTokenRevokerAdapter(_appDbContext),
            new JwtAccessTokenIssuer(jwtOptions, timeProvider),
            new RandomRefreshTokenIssuer(),
            new EntityFrameworkRefreshTokenSaverAdapter(
                _appDbContext,
                new GuidGeneratorIdentifier(),
                hasher,
                jwtOptions,
                timeProvider
            ),
            new EntityFrameworkExpiredRefreshTokenCleanerAdapter(
                _appDbContext,
                timeProvider,
                NullLogger<EntityFrameworkExpiredRefreshTokenCleanerAdapter>.Instance
            ),
            timeProvider
        );
        _controller = new AuthRefreshController(
            refresher,
            new HttpOnlyRefreshTokenCookie(new RefreshCookieOptions(), jwtOptions),
            jwtOptions,
            ProblemDetailsMapperBuilder.Build()
        )
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    private void SendCookie(string refreshToken) =>
        _controller.Request.Headers.Cookie = $"{HttpOnlyRefreshTokenCookie.Name}={refreshToken}";

    private string CookieWritten() => _controller.Response.Headers.SetCookie.ToString();

    [Fact]
    public async Task RenewTheSessionKeptInTheCookie()
    {
        var current = RefreshTokenBuilder.Build("current-refresh-token");
        _appDbContext.RefreshTokens.Add(RefreshTokenEntityBuilder.Build(current, expiresAt: Now.AddDays(1)));
        await _appDbContext.SaveChangesAsync();
        SendCookie(current.ToString());

        var response = await _controller.Refresh();

        var answer = response.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeOfType<AccessTokenResponse>();
        answer.AccessToken.ShouldNotBeNullOrWhiteSpace();
        answer.ExpiresInSeconds.ShouldBe(900);
        CookieWritten().ShouldStartWith($"{HttpOnlyRefreshTokenCookie.Name}=");
        CookieWritten().ShouldNotContain(current.ToString());
        _appDbContext.RefreshTokens.Count().ShouldBe(2);
    }

    [Theory]
    [InlineData("")]
    [InlineData("unknown")]
    public async Task FailWhenTheCookieHoldsNoSession(string refreshToken)
    {
        SendCookie(refreshToken);

        var response = await _controller.Refresh();

        var objectResult = response.Result.ShouldBeOfType<ObjectResult>();
        objectResult.Value.ShouldBeOfType<ProblemDetails>().Status.ShouldBe(StatusCodes.Status401Unauthorized);
        CookieWritten().ShouldBeEmpty();
    }
}
