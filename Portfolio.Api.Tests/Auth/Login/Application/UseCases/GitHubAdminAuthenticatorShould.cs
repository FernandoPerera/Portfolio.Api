using LanguageExt;
using NSubstitute;
using Portfolio.Api.Auth.Login.Application.Dtos;
using Portfolio.Api.Auth.Login.Application.UseCases;
using Portfolio.Api.Auth.Shared.Domain.Models;
using Portfolio.Api.Auth.Shared.Domain.Ports;
using Portfolio.Api.Shared.Domain.Errors;
using Portfolio.Api.Tests.Auth.Shared.Domain.Builders;
using Shouldly;

namespace Portfolio.Api.Tests.Auth.Login.Application.UseCases;

public class GitHubAdminAuthenticatorShould
{
    private const string Username = "admin";
    private const string RefreshTokenValue = "refresh-token";
    private const string State = "oauth-state";

    private readonly IExternalIdentityProvider _identityProvider = Substitute.For<IExternalIdentityProvider>();
    private readonly IAdminAuthorizer _adminAuthorizer = Substitute.For<IAdminAuthorizer>();
    private readonly IAdminUsernameProvider _adminUsernameProvider = Substitute.For<IAdminUsernameProvider>();
    private readonly IRefreshTokenIssuer _refreshTokenIssuer = Substitute.For<IRefreshTokenIssuer>();
    private readonly IRefreshTokenSaverRepository _refreshTokenSaver = Substitute.For<IRefreshTokenSaverRepository>();
    private readonly IExpiredRefreshTokenCleanerRepository _expiredRefreshTokenCleaner = Substitute.For<IExpiredRefreshTokenCleanerRepository>();
    private readonly GitHubAdminAuthenticator _authenticator;

    public GitHubAdminAuthenticatorShould()
    {
        _authenticator = new GitHubAdminAuthenticator(
            _identityProvider,
            _adminAuthorizer,
            _adminUsernameProvider,
            _refreshTokenIssuer,
            _refreshTokenSaver,
            _expiredRefreshTokenCleaner
        );
        _identityProvider.Identify(Arg.Any<AuthorizationCode>()).Returns(ExternalUserIdBuilder.Build());
        _adminAuthorizer.EnsureIsAdmin(Arg.Any<ExternalUserId>()).Returns(Unit.Default);
        _adminUsernameProvider.Get().Returns(AdminUsernameBuilder.Build(Username));
        _refreshTokenIssuer.Issue().Returns(RefreshTokenBuilder.Build(RefreshTokenValue));
        _refreshTokenSaver.Save(Arg.Any<RefreshToken>(), Arg.Any<AdminUsername>()).Returns(Unit.Default);
        _expiredRefreshTokenCleaner.Clean().Returns(Unit.Default);
    }

    [Fact]
    public async Task OpenASessionForTheAdmin()
    {
        var result = await _authenticator.Execute(new GitHubCallbackInfo("github-code", State, State));

        result.Match(
            refreshToken =>
            {
                refreshToken.ToString().ShouldBe(RefreshTokenValue);
                _refreshTokenSaver.Received(1).Save(
                    Arg.Is<RefreshToken>(token => token.ToString() == RefreshTokenValue),
                    Arg.Is<AdminUsername>(owner => owner.ToString() == Username)
                );
                _expiredRefreshTokenCleaner.Received(1).Clean();
            },
            error => error.ShouldBeNull()
        );
    }

    [Fact]
    public async Task NotOpenASessionWhenTheUserIsNotTheAdmin()
    {
        _adminAuthorizer.EnsureIsAdmin(Arg.Any<ExternalUserId>())
            .Returns(new ForbiddenError("This user is not allowed to manage the portfolio"));

        var result = await _authenticator.Execute(new GitHubCallbackInfo("github-code", State, State));

        result.Match(
            refreshToken => refreshToken.ShouldBeNull(),
            error =>
            {
                error.ShouldBeOfType<ForbiddenError>();
                _refreshTokenSaver.DidNotReceive().Save(Arg.Any<RefreshToken>(), Arg.Any<AdminUsername>());
            }
        );
    }

    [Fact]
    public async Task NotCallGitHubWhenTheStateDoesNotMatch()
    {
        var result = await _authenticator.Execute(new GitHubCallbackInfo("github-code", State, "another-state"));

        result.Match(
            refreshToken => refreshToken.ShouldBeNull(),
            error =>
            {
                error.ShouldBeOfType<UnauthorizedError>();
                _identityProvider.DidNotReceive().Identify(Arg.Any<AuthorizationCode>());
            }
        );
    }
}
