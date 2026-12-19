namespace Portfolio.Api.Shared.Infrastructure.Extensions;

public static class SecretsExtensions
{
    private const string DirectorySetting = "SecretsDirectory";
    private const string DockerSecretsDirectory = "/run/secrets";

    public static void AddSecretFiles(this ConfigurationManager configuration)
    {
        configuration.AddKeyPerFile(configuration[DirectorySetting] ?? DockerSecretsDirectory, optional: true);
    }
}
