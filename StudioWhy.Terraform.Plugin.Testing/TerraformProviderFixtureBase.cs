using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;

namespace StudioWhy.Terraform.Plugin.Testing;

/// <summary>
/// Starts one in-process test provider for a fixture, and stops it again. The fixture is skipped when no terraform binary is configured.
/// </summary>
public abstract class TerraformProviderFixtureBase
{
    private TerraformTestHost _host;

    /// <summary>
    /// Initializes a new instance of the <see cref="TerraformProviderFixtureBase"/> class.
    /// </summary>
    /// <param name="providerName">The name of the provider, which is also the prefix of its resource types.</param>
    protected TerraformProviderFixtureBase(string providerName)
    {
        ProviderName = providerName;
    }

    /// <summary>
    /// Gets the name of the provider.
    /// </summary>
    protected string ProviderName { get; }

    /// <summary>
    /// Registers the services, resources and data sources of the provider.
    /// </summary>
    /// <param name="services">The services of the provider host.</param>
    /// <param name="registryContext">The registry to register the resources and data sources with.</param>
    protected abstract void Configure(IServiceCollection services, IResourceRegistryContext registryContext);

    /// <summary>
    /// Called once before the provider starts, and only when a terraform binary is configured. Create the state that <see cref="Configure"/> needs here.
    /// </summary>
    protected virtual void PrepareProvider()
    {
    }

    /// <summary>
    /// Creates a terraform working directory for the provider of this fixture.
    /// </summary>
    /// <param name="configureProvider">Whether the working directory declares the provider block.</param>
    /// <returns>The new instance, which deletes its working directory when disposed.</returns>
    protected Task<ITerraformTestInstance> CreateTerraformAsync(bool configureProvider = true)
    {
        return _host.CreateTerraformTestInstanceAsync(ProviderName, configureProvider);
    }

    [OneTimeSetUp]
    public void StartProvider()
    {
        string terraformBin = Environment.GetEnvironmentVariable(TerraformTestEnvironment.BinaryVariable);
        if (string.IsNullOrEmpty(terraformBin))
        {
            Assert.Ignore(TerraformTestEnvironment.SkipMessage);
        }

        PrepareProvider();

        _host = new TerraformTestHost(terraformBin);
        _host.Start($"example.com/example/{ProviderName}", Configure);
    }

    [OneTimeTearDown]
    public async Task StopProvider()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }
}
