using System.Net;
using System.Security.Claims;
using System.Text;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Portfolio.Api.Auth.Shared.Domain.Ports;
using Microsoft.AspNetCore.Mvc.Testing;
using Portfolio.Api.Auth.Shared.Infrastructure.Adapters;
using Portfolio.Api.Auth.Shared.Infrastructure.Dtos;
using Shouldly;

namespace Portfolio.Api.Tests.Auth.Integration;

public class AuthenticationShould(PortfolioApiFactory factory) : IClassFixture<PortfolioApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    public static TheoryData<string> PublicEndpoints => new()
    {
        "v1/language",
        "v1/profile",
        "v1/timeline"
    };

    [Theory]
    [MemberData(nameof(PublicEndpoints))]
    public async Task AllowReadsWithoutToken(string url)
    {
        var response = await _client.GetAsync(url);

        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RejectCreatingAProfileWithoutToken()
    {
        var response = await _client.PostAsJsonAsync("v1/profile", new { });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RejectWritesWithAValidTokenThatIsNotFromTheAdmin()
    {
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = PortfolioApiFactory.Issuer,
            Audience = PortfolioApiFactory.Audience,
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, "someone-else")]),
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(PortfolioApiFactory.SigningKey)),
                SecurityAlgorithms.HmacSha256
            )
        });
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.PostAsJsonAsync("v1/language", new { languageCode = "fr", name = "French" });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task RotateTheRefreshTokenThroughTheCookie()
    {
        var refreshToken = await OpenSession();

        var response = await Post("v1/auth/refresh", refreshToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        RefreshTokenOf(response).ShouldNotBe(refreshToken);
        (await response.Content.ReadFromJsonAsync<AccessTokenResponse>())!.AccessToken.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task RevokeTheSessionWhenARefreshTokenIsReused()
    {
        var refreshToken = await OpenSession();
        var latest = RefreshTokenOf(await Post("v1/auth/refresh", refreshToken));

        var reuse = await Post("v1/auth/refresh", refreshToken);
        var afterReuse = await Post("v1/auth/refresh", latest);

        reuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        afterReuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RejectRefreshingAfterLogout()
    {
        var refreshToken = await OpenSession();
        var logout = await Post("v1/auth/logout", refreshToken);

        var response = await Post("v1/auth/refresh", refreshToken);

        logout.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("v1/auth/refresh", HttpStatusCode.Unauthorized)]
    [InlineData("v1/auth/logout", HttpStatusCode.NoContent)]
    public async Task AnswerARequestWithoutACookie(string path, HttpStatusCode expected)
    {
        var response = await _client.PostAsync(path, null);

        response.StatusCode.ShouldBe(expected);
    }

    [Theory]
    [InlineData("http://localhost:3000", true)]
    [InlineData("https://someone-else.test", false)]
    public async Task OnlyLetTheWebSendCredentials(string origin, bool allowed)
    {
        var preflight = new HttpRequestMessage(HttpMethod.Options, "v1/auth/refresh");
        preflight.Headers.Add("Origin", origin);
        preflight.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await _client.SendAsync(preflight);

        response.Headers.Contains("Access-Control-Allow-Credentials").ShouldBe(allowed);
    }

    [Theory]
    [InlineData("PATCH")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task LetTheWebWriteTheContent(string method)
    {
        var preflight = new HttpRequestMessage(HttpMethod.Options, "v1/ways-of-working/order");
        preflight.Headers.Add("Origin", "http://localhost:3000");
        preflight.Headers.Add("Access-Control-Request-Method", method);

        var response = await _client.SendAsync(preflight);

        response.Headers.GetValues("Access-Control-Allow-Methods").Single().ShouldContain(method);
    }

    private Task<HttpResponseMessage> Post(string path, string refreshToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add("Cookie", $"{HttpOnlyRefreshTokenCookie.Name}={refreshToken}");

        return factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false }).SendAsync(request);
    }

    private static string RefreshTokenOf(HttpResponseMessage response) =>
        Uri.UnescapeDataString(response.Headers.GetValues("Set-Cookie").Single().Split(';')[0].Split('=', 2)[1]);

    private async Task<string> OpenSession()
    {
        using var scope = factory.Services.CreateScope();
        var refreshToken = scope.ServiceProvider.GetRequiredService<IRefreshTokenIssuer>().Issue()
            .IfLeft(error => throw new Exception("Error issuing the refresh token, error: " + error.Message));
        var owner = scope.ServiceProvider.GetRequiredService<IAdminUsernameProvider>().Get()
            .IfLeft(error => throw new Exception("Error reading the owner, error: " + error.Message));
        await scope.ServiceProvider.GetRequiredService<IRefreshTokenSaverRepository>().Save(refreshToken, owner);

        return refreshToken.ToString();
    }
}
