using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Testing;
using Tfplugin6Registry = StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceRegistry;
using Tfplugin6SchemaBuilder = StudioWhy.Terraform.Plugin.Schemas.Tfplugin6.SchemaBuilder;
using Tfplugin6TypeBuilder = StudioWhy.Terraform.Plugin.Schemas.Types.Tfplugin6.TerraformTypeBuilder;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// Registers the TestResource model in the tfplugin6 registry.
/// </summary>
[TestFixture(Category = TestCategory.Unit)]
internal class Tfplugin6ResourceRegistry_Tests
{
    private const string ResourceName = "test_resource";
    private const string DataSourceName = "test_data_source";

    private static Tfplugin6Registry BuildRegistry()
    {
        ResourceRegistryRegistration resource = new ResourceRegistryRegistration(ResourceName, typeof(TestResource));
        DataSourceRegistryRegistration dataSource = new DataSourceRegistryRegistration(DataSourceName, typeof(TestResource));
        Tfplugin6SchemaBuilder builder = new(NullLogger<Tfplugin6SchemaBuilder>.Instance, new Tfplugin6TypeBuilder(), new TerraformAttributeResolver());
        return new Tfplugin6Registry(builder, new[] { resource }, new[] { dataSource });
    }

    [Test]
    public void Constructor_WithAResource_RegistersItsSchemaAndType()
    {
        Tfplugin6Registry registry = BuildRegistry();

        Assert.That(registry.Schemas.Keys, Is.EquivalentTo(new[] { ResourceName }));
        Assert.That(registry.Schemas[ResourceName], Is.InstanceOf<Tfplugin6.Schema>());
        Assert.That(registry.Types.Keys, Is.EquivalentTo(new[] { ResourceName }));
        Assert.That(registry.Types[ResourceName], Is.EqualTo(typeof(TestResource)));
    }

    [Test]
    public void Constructor_WithADataSource_RegistersItsSchemaAndType()
    {
        Tfplugin6Registry registry = BuildRegistry();

        Assert.That(registry.DataSchemas.Keys, Is.EquivalentTo(new[] { DataSourceName }));
        Assert.That(registry.DataSchemas[DataSourceName], Is.InstanceOf<Tfplugin6.Schema>());
        Assert.That(registry.DataTypes.Keys, Is.EquivalentTo(new[] { DataSourceName }));
        Assert.That(registry.DataTypes[DataSourceName], Is.EqualTo(typeof(TestResource)));
    }
}
