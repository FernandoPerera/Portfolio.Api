namespace Portfolio.Api.Shared.Infrastructure.Options;

public record ProxyOptions
{
    public const string SectionName = "ForwardedHeaders";

    public string[] KnownNetworks { get; init; } = [];
}
