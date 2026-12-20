using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Shouldly;

namespace Portfolio.Api.Tests.Auth.Integration;

public class SecretFilesShould
{
    [Fact]
    public async Task ReadASettingFromAFileNamedAfterIt()
    {
        var secrets = Directory.CreateTempSubdirectory();
        await File.WriteAllTextAsync(Path.Combine(secrets.FullName, "AllowedHosts"), "api.secret.test\n");
        using var factory = new PortfolioApiFactory()
            .WithWebHostBuilder(builder => builder.UseSetting("SecretsDirectory", secrets.FullName));

        var context = await factory.Server.SendAsync(context =>
        {
            context.Request.Method = HttpMethods.Get;
            context.Request.Scheme = "https";
            context.Request.Host = new HostString("api.secret.test");
            context.Request.Path = "/health";
        });

        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        secrets.Delete(recursive: true);
    }
}
