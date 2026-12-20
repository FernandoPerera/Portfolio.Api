using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Portfolio.Api.Tests.Auth.Integration;

public class ProxyHeadersShould
{
    private const string Proxy = "172.20.0.2";
    private const string Stranger = "203.0.113.9";

    [Fact]
    public async Task LimitEachVisitorBehindAKnownProxyOnItsOwn()
    {
        using var factory = BehindProxy();
        await SpendTheQuota(factory, Proxy, "198.51.100.1");

        var sameVisitor = await GetProfile(factory, Proxy, "198.51.100.1");
        var otherVisitor = await GetProfile(factory, Proxy, "198.51.100.2");

        sameVisitor.ShouldBe(StatusCodes.Status429TooManyRequests);
        otherVisitor.ShouldNotBe(StatusCodes.Status429TooManyRequests);
    }

    [Fact]
    public async Task IgnoreTheForwardedAddressOfAnUnknownSender()
    {
        using var factory = BehindProxy();
        await SpendTheQuota(factory, Stranger, "198.51.100.1");

        var response = await GetProfile(factory, Stranger, "198.51.100.2");

        response.ShouldBe(StatusCodes.Status429TooManyRequests);
    }

    [Theory]
    [InlineData("api.portfolio.test", false)]
    [InlineData("another.test", true)]
    public async Task AnswerOnlyToTheAllowedHosts(string host, bool rejected)
    {
        using var factory = new PortfolioApiFactory()
            .WithWebHostBuilder(builder => builder.UseSetting("AllowedHosts", "api.portfolio.test"));

        var context = await factory.Server.SendAsync(context =>
        {
            context.Request.Method = HttpMethods.Get;
            context.Request.Scheme = "https";
            context.Request.Host = new HostString(host);
            context.Request.Path = "/health";
        });

        (context.Response.StatusCode == StatusCodes.Status400BadRequest).ShouldBe(rejected);
    }

    [Fact]
    public void NotStartWithAMalformedProxyNetwork()
    {
        using var factory = new PortfolioApiFactory()
            .WithWebHostBuilder(builder => builder.UseSetting("ForwardedHeaders:KnownNetworks:0", "caddy"));

        Should.Throw<Exception>(() => factory.CreateClient());
    }

    private static WebApplicationFactory<Program> BehindProxy() =>
        new RateLimitedApiFactory()
            .WithWebHostBuilder(builder => builder.UseSetting("ForwardedHeaders:KnownNetworks:0", "172.20.0.0/16"));

    private static async Task SpendTheQuota(WebApplicationFactory<Program> factory, string sender, string visitor)
    {
        for (var i = 0; i < RateLimitedApiFactory.PermitLimit; i++)
        {
            await GetProfile(factory, sender, visitor);
        }
    }

    private static async Task<int> GetProfile(WebApplicationFactory<Program> factory, string sender, string visitor)
    {
        var context = await factory.Server.SendAsync(context =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(sender);
            context.Request.Method = HttpMethods.Get;
            context.Request.Scheme = "https";
            context.Request.Host = new HostString("localhost");
            context.Request.Path = "/v1/profile";
            context.Request.Headers["X-Forwarded-For"] = visitor;
        });

        return context.Response.StatusCode;
    }
}
