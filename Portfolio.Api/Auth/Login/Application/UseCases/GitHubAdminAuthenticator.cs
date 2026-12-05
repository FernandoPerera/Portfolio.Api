using LanguageExt;
using Portfolio.Api.Auth.Login.Application.Dtos;
using Portfolio.Api.Auth.Shared.Domain.Models;
using Portfolio.Api.Auth.Shared.Domain.Ports;
using Portfolio.Api.Shared.Domain.Errors;

namespace Portfolio.Api.Auth.Login.Application.UseCases;

public class GitHubAdminAuthenticator(
    IExternalIdentityProvider identityProvider,
    IAdminAuthorizer adminAuthorizer,
    IAdminUsernameProvider adminUsernameProvider,
    IRefreshTokenIssuer refreshTokenIssuer,
    IRefreshTokenSaverRepository refreshTokenSaver,
    IExpiredRefreshTokenCleanerRepository expiredRefreshTokenCleaner
)
{
    public async Task<Either<DomainError, RefreshToken>> Execute(GitHubCallbackInfo callbackInfo)
    {
        return await (
            from state in OAuthState.Create(callbackInfo.State).ToAsync()
            from expectedState in OAuthState.Create(callbackInfo.ExpectedState).ToAsync()
            from _ in state.EnsureMatches(expectedState).ToAsync()
            from authorizationCode in AuthorizationCode.Create(callbackInfo.Code).ToAsync()
            from userId in identityProvider.Identify(authorizationCode).ToAsync()
            from __ in adminAuthorizer.EnsureIsAdmin(userId).ToAsync()
            from owner in adminUsernameProvider.Get().ToAsync()
            from refreshToken in refreshTokenIssuer.Issue().ToAsync()
            from ___ in refreshTokenSaver.Save(refreshToken, owner).ToAsync()
            from ____ in expiredRefreshTokenCleaner.Clean().ToAsync()
            select refreshToken
        );
    }
}
