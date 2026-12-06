using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using StudioWhy.Terraform.Plugin.ProviderConfig;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

/// <summary>
/// Starts one in-process lifecycle test provider for a fixture and skips the fixture when no terraform binary is configured.
/// </summary>
public abstract class LifecycleFixtureBase : TerraformProviderFixtureBase
{
    protected const string LifecycleProviderName = "lifecycle";
    protected const string ResourceType = LifecycleProviderName + "_resource";
    protected const string DataSourceType = LifecycleProviderName + "_lookup";

    protected LifecycleFixtureBase()
        : base(LifecycleProviderName)
    {
    }

    protected LifecycleStore Store { get; private set; }

    protected LifecycleConfigurator Configurator { get; private set; }

    protected override void PrepareProvider()
    {
        Store = new LifecycleStore();
        Configurator = new LifecycleConfigurator();
    }

    protected override void Configure(IServiceCollection services, IResourceRegistryContext registryContext)
    {
        services.AddSingleton(Store);
        services.AddSingleton(Configurator);
        services.AddTerraformProviderConfigurator<LifecycleConfiguration, LifecycleConfigurator>();
        services.AddSingleton<IResourceProvider<LifecycleResource>, LifecycleResourceProvider>();
        services.AddSingleton<IDataSourceProvider<LifecycleDataSource>, LifecycleDataSourceProvider>();
        registryContext.RegisterResource<LifecycleResource>(ResourceType);
        registryContext.RegisterDataSource<LifecycleDataSource>(DataSourceType);
    }
}
