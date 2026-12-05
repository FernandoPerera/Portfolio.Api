using Microsoft.AspNetCore.Http;
using Portfolio.Api.Auth.Shared.Infrastructure.Adapters;
using Portfolio.Api.Auth.Shared.Infrastructure.Options;
using Portfolio.Api.Tests.Auth.Shared.Domain.Builders;
using Shouldly;

namespace Portfolio.Api.Tests.Auth.Shared.Infrastructure.Adapters;

public class HttpOnlyRefreshTokenCookieShould
{
    private static HttpOnlyRefreshTokenCookie Cookie(bool secure = true) =>
        new(new RefreshCookieOptions { Secure = secure }, new JwtOptions { RefreshTokenDays = 7 });

    private static string Written(DefaultHttpContext context) =>
        context.Response.Headers.SetCookie.ToString().ToLowerInvariant();

    [Fact]
    public void KeepTheTokenOutOfReachOfScripts()
    {
        var context = new DefaultHttpContext();

        Cookie().Write(context.Response, RefreshTokenBuilder.Build("the-token"));

        var written = Written(context);
        written.ShouldStartWith("refresh_token=the-token;");
        written.ShouldContain("httponly");
        written.ShouldContain("samesite=strict");
        written.ShouldContain("path=/v1/auth");
        written.ShouldContain("max-age=604800");
        written.ShouldContain("secure");
        written.ShouldNotContain("domain=");
    }

    [Fact]
    public void AllowAPlainConnectionWhenConfiguredSo()
    {
        var context = new DefaultHttpContext();

        Cookie(secure: false).Write(context.Response, RefreshTokenBuilder.Build("the-token"));

        Written(context).ShouldNotContain("secure");
    }

    [Fact]
    public void ReadTheTokenOfTheRequest()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = "refresh_token=the-token";

        Cookie().Read(context.Request)
            .Match(
                value => value.ShouldBe("the-token"),
                () => Assert.Fail("There should be a token")
            );
    }

    [Theory]
    [InlineData("")]
    [InlineData("refresh_token=")]
    [InlineData("other=the-token")]
    public void FindNoTokenWhenTheRequestBringsNone(string header)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = header;

        Cookie().Read(context.Request).IsNone.ShouldBeTrue();
    }

    [Fact]
    public void MakeTheBrowserForgetTheToken()
    {
        var context = new DefaultHttpContext();

        Cookie().Clear(context.Response);

        var written = Written(context);
        written.ShouldStartWith("refresh_token=;");
        written.ShouldContain("expires=thu, 01 jan 1970");
        written.ShouldContain("path=/v1/auth");
    }
}
