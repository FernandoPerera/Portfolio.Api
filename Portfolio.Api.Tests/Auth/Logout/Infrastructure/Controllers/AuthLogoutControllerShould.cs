using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Api.Auth.Logout.Application.UseCases;
using Portfolio.Api.Auth.Logout.Infrastructure.Controllers;
using Portfolio.Api.Auth.Shared.Infrastructure.Options;
using Portfolio.Api.Auth.Shared.Infrastructure.Adapters;
using Portfolio.Api.Shared.Infrastructure.Data;
using Portfolio.Api.Tests.Auth.Shared.Domain.Builders;
using Portfolio.Api.Tests.Auth.Shared.Infrastructure.Builders;
using Portfolio.Api.Tests.Shared.Infrastructure.Builders;
using Portfolio.Api.Tests.Shared.Infrastructure;
using Shouldly;

namespace Portfolio.Api.Tests.Auth.Logout.Infrastructure.Controllers;

public class AuthLogoutControllerShould : IDisposable
{
    private const string OwnerRefreshTokenValue = "owner-refresh-token";
    private const string OtherOwnerRefreshTokenValue = "other-owner-refresh-token";
    private const string Owner = "admin";
    private const string OtherOwner = "someone-else";

    private readonly AppDbContext _appDbContext;
    private readonly AuthLogoutController _controller;

    public AuthLogoutControllerShould()
    {
        _appDbContext = PostgresTestDatabase.CreateContext();
        var closer = new SessionCloser(
            new Sha256RefreshTokenHasher(),
            new EntityFrameworkRefreshTokenFinderAdapter(_appDbContext),
            new EntityFrameworkRefreshTokenRevokerAdapter(_appDbContext)
        );
        _controller = new AuthLogoutController(
            closer,
            new HttpOnlyRefreshTokenCookie(new RefreshCookieOptions(), new JwtOptions()),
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
    public async Task CloseTheSessionOfTheOwner()
    {
        var consumed = RefreshTokenBuilder.Build("consumed-refresh-token");
        var current = RefreshTokenBuilder.Build(OwnerRefreshTokenValue);
        var otherOwner = RefreshTokenBuilder.Build(OtherOwnerRefreshTokenValue);
        _appDbContext.RefreshTokens.Add(RefreshTokenEntityBuilder.Build(consumed, Owner, consumedAt: DateTimeOffset.UtcNow));
        _appDbContext.RefreshTokens.Add(RefreshTokenEntityBuilder.Build(current, Owner));
        _appDbContext.RefreshTokens.Add(RefreshTokenEntityBuilder.Build(otherOwner, OtherOwner));
        await _appDbContext.SaveChangesAsync();

        SendCookie(current.ToString());

        var response = await _controller.Logout();

        response.ShouldBeOfType<NoContentResult>();
        CookieWritten().ShouldStartWith($"{HttpOnlyRefreshTokenCookie.Name}=;");
        _appDbContext.RefreshTokens.Select(token => token.Owner).ToList().ShouldBe([OtherOwner]);
    }

    [Fact]
    public async Task CloseNothingWhenTheRefreshTokenIsUnknown()
    {
        var other = RefreshTokenBuilder.Build(OtherOwnerRefreshTokenValue);
        _appDbContext.RefreshTokens.Add(RefreshTokenEntityBuilder.Build(other, OtherOwner));
        await _appDbContext.SaveChangesAsync();

        SendCookie("unknown");

        var response = await _controller.Logout();

        response.ShouldBeOfType<NoContentResult>();
        _appDbContext.RefreshTokens.Count().ShouldBe(1);
    }

    [Fact]
    public async Task SucceedWhenThereIsNoCookie()
    {
        var response = await _controller.Logout();

        response.ShouldBeOfType<NoContentResult>();
        CookieWritten().ShouldStartWith($"{HttpOnlyRefreshTokenCookie.Name}=;");
    }

    public void Dispose()
    {
        _appDbContext.Dispose();
    }
}
