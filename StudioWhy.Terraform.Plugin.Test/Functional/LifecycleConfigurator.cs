using System.Threading.Tasks;
using StudioWhy.Terraform.Plugin.ProviderConfig;
using StudioWhy.Terraform.Plugin.ResourceProvider;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

/// <summary>
/// Accepts a missing endpoint or an https endpoint and fails for anything else.
/// </summary>
public class LifecycleConfigurator : IProviderConfigurator<LifecycleConfiguration>
{
    public const string RequiredScheme = "https://";

    public string ConfiguredEndpoint { get; private set; }

    public Task ConfigureAsync(LifecycleConfiguration config)
    {
        if (config.Endpoint is not null && !config.Endpoint.StartsWith(RequiredScheme, System.StringComparison.Ordinal))
        {
            throw new TerraformResourceProviderException($"The endpoint {config.Endpoint} is not an https address.");
        }

        ConfiguredEndpoint = config.Endpoint;
        return Task.CompletedTask;
    }
}
