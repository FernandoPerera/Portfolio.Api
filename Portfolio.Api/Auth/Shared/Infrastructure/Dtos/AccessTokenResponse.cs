namespace Portfolio.Api.Auth.Shared.Infrastructure.Dtos;

public record AccessTokenResponse(string AccessToken, int ExpiresInSeconds);
