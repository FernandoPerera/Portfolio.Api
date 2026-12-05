using LanguageExt;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using Portfolio.Api.Auth.Login.Application.UseCases;
using Portfolio.Api.Auth.Login.Infrastructure.Controllers;
using Portfolio.Api.Auth.Login.Infrastructure.Cookies;
using Portfolio.Api.Auth.Shared.Domain.Models;
using Portfolio.Api.Auth.Shared.Domain.Ports;
using Portfolio.Api.Auth.Shared.Infrastructure.Options;
using Portfolio.Api.Auth.Shared.Infrastructure.Ports;
using Portfolio.Api.Tests.Auth.Shared.Domain.Builders;
using Portfolio.Api.Tests.Shared.Infrastructure.Builders;
using Shouldly;

namespace Portfolio.Api.Tests.Auth.Login.Infrastructure.Controllers;

public class GitHubAdminAuthenticationControllerShould
{
    private const string FrontendRedirectUri = "https://portfolio.test/admin";
    private const string RefreshTokenValue = "refresh-token";
    private const string State = "oauth-state";

    private readonly IExternalIdentityProvider _identityProvider = Substitute.For<IExternalIdentityProvider>();
    private readonly IAdminAuthorizer _adminAuthorizer = Substitute.For<IAdminAuthorizer>();
    private readonly IAdminUsernameProvider _adminUsernameProvider = Substitute.For<IAdminUsernameProvider>();
    private readonly IRefreshTokenIssuer _refreshTokenIssuer = Substitute.For<IRefreshTokenIssuer>();
    private readonly IRefreshTokenSaverRepository _refreshTokenSaver = Substitute.For<IRefreshTokenSaverRepository>();
    private readonly IExpiredRefreshTokenCleanerRepository _expiredRefreshTokenCleaner = Substitute.For<IExpiredRefreshTokenCleanerRepository>();
    private readonly IRefreshTokenCookie _refreshTokenCookie = Substitute.For<IRefreshTokenCookie>();
    private readonly GitHubAdminAuthenticationController _controller;

    public GitHubAdminAuthenticationControllerShould()
    {
        var authenticator = new GitHubAdminAuthenticator(
            _identityProvider,
            _adminAuthorizer,
            _adminUsernameProvider,
            _refreshTokenIssuer,
            _refreshTokenSaver,
            _expiredRefreshTokenCleaner
        );
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers.Cookie = $"{OAuthStateCookie.Name}={State}";
        _controller = new GitHubAdminAuthenticationController(
            authenticator,
            new AuthOptions { FrontendRedirectUri = FrontendRedirectUri },
            _refreshTokenCookie,
            ProblemDetailsMapperBuilder.Build()
        )
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
        _identityProvider.Identify(Arg.Any<AuthorizationCode>()).Returns(ExternalUserIdBuilder.Build());
        _adminAuthorizer.EnsureIsAdmin(Arg.Any<ExternalUserId>()).Returns(Unit.Default);
        _adminUsernameProvider.Get().Returns(AdminUsernameBuilder.Build("admin"));
        _refreshTokenIssuer.Issue().Returns(RefreshTokenBuilder.Build(RefreshTokenValue));
        _refreshTokenSaver.Save(Arg.Any<RefreshToken>(), Arg.Any<AdminUsername>()).Returns(Unit.Default);
        _expiredRefreshTokenCleaner.Clean().Returns(Unit.Default);
    }

    [Fact]
    public async Task GoBackToTheWebKeepingTheSessionInACookie()
    {
        var response = await _controller.Callback("github-code", State);

        response.ShouldBeOfType<RedirectResult>().Url.ShouldBe(FrontendRedirectUri);
        _refreshTokenCookie.Received(1).Write(
            _controller.Response,
            Arg.Is<RefreshToken>(token => token.ToString() == RefreshTokenValue)
        );
        _controller.Response.Headers.SetCookie.ToString().ShouldContain($"{OAuthStateCookie.Name}=;");
    }

    [Fact]
    public async Task RejectTheCallbackWhenTheStateIsNotTheOneInTheCookie()
    {
        var response = await _controller.Callback("github-code", "forged-state");

        var objectResult = response.ShouldBeOfType<ObjectResult>();
        objectResult.Value.ShouldBeOfType<ProblemDetails>().Status.ShouldBe(StatusCodes.Status401Unauthorized);
        _refreshTokenCookie.DidNotReceive().Write(Arg.Any<HttpResponse>(), Arg.Any<RefreshToken>());
    }
}
