using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Portfolio.Api.Tests.Shared.Infrastructure;

namespace Portfolio.Api.Tests.Auth.Integration;

public class PortfolioApiFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "portfolio-api";
    public const string Audience = "portfolio-clients";
    public const string SigningKey = "a-signing-key-with-at-least-32-bytes!";
    public const string AdminUsername = "admin";
    public const string AdminGitHubUserId = "12345";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Database:ConnectionString", PostgresTestDatabase.CreateConnectionString());
        builder.UseSetting("Jwt:Issuer", Issuer);
        builder.UseSetting("Jwt:Audience", Audience);
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        builder.UseSetting("GitHub:ClientId", "client-id");
        builder.UseSetting("GitHub:ClientSecret", "client-secret");
        builder.UseSetting("GitHub:RedirectUri", "https://portfolio.test/v1/auth/github/callback");
        builder.UseSetting("Auth:FrontendRedirectUri", "https://portfolio.test/login");
        builder.UseSetting("Admin:Username", AdminUsername);
        builder.UseSetting("Admin:GitHubUserId", AdminGitHubUserId);
        builder.UseSetting("Contact:Sender", "web@portfolio.test");
        builder.UseSetting("Contact:Recipient", "owner@portfolio.test");
        builder.UseSetting("Contact:Smtp:Host", "localhost");
        builder.UseSetting("Contact:Smtp:Port", "1");
        builder.UseSetting("Contact:Retry:PausesInSeconds:0", "0");
        builder.UseSetting("Contact:Retry:PausesInSeconds:1", "0");
        builder.UseSetting("Contact:Retry:PausesInSeconds:2", "0");
        builder.UseSetting("RateLimiting:Contact:PermitLimit", "1000");
        builder.UseSetting("RateLimiting:Auth:PermitLimit", "1000");
        builder.UseSetting("RateLimiting:Public:PermitLimit", "1000");
    }
}
