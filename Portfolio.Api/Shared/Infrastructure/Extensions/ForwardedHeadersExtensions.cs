using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using IPNetwork = System.Net.IPNetwork;
using Portfolio.Api.Shared.Infrastructure.Options;

namespace Portfolio.Api.Shared.Infrastructure.Extensions;

public static class ForwardedHeadersExtensions
{
    public static void AddProxyHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ProxyOptions>()
            .Bind(configuration.GetSection(ProxyOptions.SectionName))
            .Validate(
                proxy => proxy.KnownNetworks.All(network => IPNetwork.TryParse(network, out _)),
                $"{ProxyOptions.SectionName}:{nameof(ProxyOptions.KnownNetworks)} must be networks in CIDR notation")
            .ValidateOnStart();

        services.AddOptions<ForwardedHeadersOptions>()
            .Configure<IOptions<ProxyOptions>>((forwarded, proxy) =>
            {
                forwarded.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                foreach (var network in proxy.Value.KnownNetworks)
                {
                    forwarded.KnownIPNetworks.Add(IPNetwork.Parse(network));
                }
            });
    }
}
