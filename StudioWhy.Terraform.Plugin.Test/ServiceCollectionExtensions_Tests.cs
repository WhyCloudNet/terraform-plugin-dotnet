using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ProviderConfig;
using StudioWhy.Terraform.Plugin.ProviderConfig.Tfplugin6;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6;
using StudioWhy.Terraform.Plugin.Schemas.Tfplugin6;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Test.Services;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test;

[TestFixture(Category = TestCategory.Unit)]
internal class ServiceCollectionExtensions_Tests
{
    private const string ProviderName = "example.com/example/dotnetsample";
    private const string ResourceName = "example_resource";
    private const string DataSourceName = "example_data_source";

    private ServiceCollection _services;

    [SetUp]
    public void SetUp()
    {
        _services = new ServiceCollection();
        _services.AddLogging();
    }

    private ServiceProvider BuildWithOptions()
    {
        _services.Configure<TerraformPluginHostOptions>(options => options.FullProviderName = ProviderName);
        return _services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    [Test]
    public void AddTerraformPluginCore_WhenCalled_ReturnsTheSameCollection()
    {
        Assert.That(_services.AddTerraformPluginCore(), Is.SameAs(_services));
    }

    [Test]
    public void AddTerraformPluginCore_WhenCalled_RegistersTheSchemaAndSerializationServices()
    {
        _services.AddTerraformPluginCore();
        ServiceProvider provider = BuildWithOptions();

        Assert.That(provider.GetRequiredService<ISchemaBuilder>(), Is.TypeOf<SchemaBuilder>());
        Assert.That(provider.GetRequiredService<IDynamicValueSerializer>(), Is.TypeOf<DefaultDynamicValueSerializer>());
    }

    [Test]
    public void AddTerraformPluginCore_WhenATransientServiceIsResolvedTwice_RegistersTheTransientServicesAsNewInstancesEachTime()
    {
        _services.AddTerraformPluginCore();
        ServiceProvider provider = BuildWithOptions();

        Assert.That(provider.GetRequiredService<ISchemaBuilder>(), Is.Not.SameAs(provider.GetRequiredService<ISchemaBuilder>()));
    }

    [Test]
    public void AddTerraformPluginCore_WhenAResourceIsRegistered_ResolvesTheHostsOfARegisteredResource()
    {
        _services.AddTerraformPluginCore();
        _services.AddTerraformResourceRegistry().RegisterResource<ProtocolTestObject>(ResourceName);
        _services.AddSingleton<IResourceProvider<ProtocolTestObject>, FakeProviderBackend>();
        _services.AddSingleton<IDataSourceProvider<ProtocolTestObject>, FakeProviderBackend>();
        ServiceProvider provider = BuildWithOptions();

        Assert.That(provider.GetRequiredService<ResourceProviderHost<ProtocolTestObject>>(), Is.Not.Null);
        Assert.That(provider.GetRequiredService<DataSourceProviderHost<ProtocolTestObject>>(), Is.Not.Null);
    }

    [Test]
    public void AddTerraformResourceRegistry_WhenCalled_RegistersTheRegistryAsASingleton()
    {
        _services.AddTerraformPluginCore();
        _services.AddTerraformResourceRegistry();
        ServiceProvider provider = BuildWithOptions();

        Assert.That(provider.GetRequiredService<ResourceRegistry>(), Is.SameAs(provider.GetRequiredService<ResourceRegistry>()));
    }

    [Test]
    public void AddTerraformResourceRegistry_WhenCalled_ReturnsAContextThatRegistersIntoTheSameCollection()
    {
        _services.AddTerraformPluginCore();
        IResourceRegistryContext context = _services.AddTerraformResourceRegistry();

        context.RegisterResource<ProtocolTestObject>(ResourceName);
        context.RegisterDataSource<ProtocolTestObject>(DataSourceName);
        ResourceRegistry registry = BuildWithOptions().GetRequiredService<ResourceRegistry>();

        Assert.That(registry.Types.Keys, Is.EqualTo(new[] { ResourceName }));
        Assert.That(registry.DataTypes.Keys, Is.EqualTo(new[] { DataSourceName }));
    }

    [Test]
    public void AddTerraformResourceRegistry_WithADuplicateResourceName_FailsWithAnArgumentExceptionWhenTheRegistryIsResolved()
    {
        _services.AddTerraformPluginCore();
        IResourceRegistryContext context = _services.AddTerraformResourceRegistry();
        context.RegisterResource<ProtocolTestObject>(ResourceName);
        context.RegisterResource<ProtocolTestObject>(ResourceName);
        ServiceProvider provider = BuildWithOptions();

        Assert.Throws<ArgumentException>(() => provider.GetRequiredService<ResourceRegistry>());
    }

    [Test]
    public void AddTerraformResourceRegistry_WithoutAProviderName_FailsOptionsValidation()
    {
        _services.AddTerraformResourceRegistry();
        ServiceProvider provider = _services.BuildServiceProvider();

        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(() => _ = provider.GetRequiredService<IOptions<TerraformPluginHostOptions>>().Value);

        Assert.That(exception.Failures, Has.One.Contain(nameof(TerraformPluginHostOptions.FullProviderName)));
    }

    [Test]
    public void AddTerraformResourceRegistry_WithAProviderName_PassesOptionsValidation()
    {
        _services.AddTerraformResourceRegistry();
        _services.Configure<TerraformPluginHostOptions>(options => options.FullProviderName = ProviderName);

        TerraformPluginHostOptions options = _services.BuildServiceProvider().GetRequiredService<IOptions<TerraformPluginHostOptions>>().Value;

        Assert.That(options.FullProviderName, Is.EqualTo(ProviderName));
        Assert.That(options.DebugMode, Is.False);
    }

    [Test]
    public async Task AddTerraformProviderConfigurator_WhenCalled_RegistersTheConfiguratorAndTheConfigurationSchema()
    {
        _services.AddTerraformPluginCore();
        _services.AddSingleton<FakeProviderBackend>();
        _services.AddTerraformProviderConfigurator<ProtocolTestObject, FakeProviderBackend>();
        ServiceProvider provider = BuildWithOptions();

        ProviderConfigurationRegistry registry = provider.GetRequiredService<ProviderConfigurationRegistry>();
        IProviderConfigurator<ProtocolTestObject> configurator = provider.GetRequiredService<IProviderConfigurator<ProtocolTestObject>>();
        await configurator.ConfigureAsync(new ProtocolTestObject { Name = ProtocolTestData.PlannedName });

        Assert.That(registry.ConfigurationType, Is.EqualTo(typeof(ProtocolTestObject)));
        Assert.That(registry.ConfigurationSchema.Block.Attributes, Has.Count.EqualTo(2));
        Assert.That(provider.GetRequiredService<FakeProviderBackend>().Configured.Name, Is.EqualTo(ProtocolTestData.PlannedName));
    }

    [Test]
    public void AddTerraformProviderConfigurator_WithoutTheCoreServices_FailsWhenTheRegistryIsResolved()
    {
        _services.AddSingleton<FakeProviderBackend>();
        _services.AddTerraformProviderConfigurator<ProtocolTestObject, FakeProviderBackend>();
        ServiceProvider provider = _services.BuildServiceProvider();

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<ProviderConfigurationRegistry>());
    }
}
