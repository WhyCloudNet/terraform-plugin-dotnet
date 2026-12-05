using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ProviderConfig;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

/// <summary>
/// Starts one in-process lifecycle test provider for a fixture and skips the fixture when no terraform binary is configured.
/// </summary>
public abstract class LifecycleFixtureBase
{
    protected const string ProviderName = "lifecycle";
    protected const string ResourceType = ProviderName + "_resource";
    protected const string DataSourceType = ProviderName + "_lookup";

    private TerraformTestHost _host;

    protected LifecycleStore Store { get; private set; }

    protected LifecycleConfigurator Configurator { get; private set; }

    [OneTimeSetUp]
    public void StartProvider()
    {
        string terraformBin = Environment.GetEnvironmentVariable(TerraformTestEnvironment.BinaryVariable);
        if (string.IsNullOrEmpty(terraformBin))
        {
            Assert.Ignore(TerraformTestEnvironment.SkipMessage);
        }

        Store = new LifecycleStore();
        Configurator = new LifecycleConfigurator();

        _host = new TerraformTestHost(terraformBin);
        _host.Start($"example.com/example/{ProviderName}", Configure);
    }

    [OneTimeTearDown]
    public async Task StopProvider()
    {
        if (_host != null)
        {
            await _host.DisposeAsync();
        }
    }

    protected Task<ITerraformTestInstance> CreateTerraformAsync(bool configureProvider = true)
    {
        return _host.CreateTerraformTestInstanceAsync(ProviderName, configureProvider);
    }

    private void Configure(IServiceCollection services, IResourceRegistryContext registryContext)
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
