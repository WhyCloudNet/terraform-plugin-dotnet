using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Test.Services;
using StudioWhy.Terraform.Plugin.Testing;
using Tfplugin5Registry = StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceRegistry;
using Tfplugin5SchemaBuilder = StudioWhy.Terraform.Plugin.Schemas.Tfplugin5.SchemaBuilder;
using Tfplugin5TypeBuilder = StudioWhy.Terraform.Plugin.Schemas.Tfplugin5.TerraformTypeBuilder;
using Tfplugin6Registry = StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceRegistry;
using Tfplugin6SchemaBuilder = StudioWhy.Terraform.Plugin.Schemas.Tfplugin6.SchemaBuilder;
using Tfplugin6TypeBuilder = StudioWhy.Terraform.Plugin.Schemas.Types.Tfplugin6.TerraformTypeBuilder;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// What the tests look at in a registry: the names, the types and the schema attribute names, the same for tfplugin5 and tfplugin6.
/// </summary>
internal sealed record RegistryView(
    IReadOnlyDictionary<string, Type> ResourceTypes,
    IReadOnlyDictionary<string, Type> DataSourceTypes,
    IReadOnlyDictionary<string, IReadOnlyList<string>> ResourceAttributes,
    IReadOnlyDictionary<string, IReadOnlyList<string>> DataSourceAttributes);

[TestFixture(ProtocolVersion.Tfplugin5, Category = TestCategory.Unit)]
[TestFixture(ProtocolVersion.Tfplugin6, Category = TestCategory.Unit)]
internal class ResourceRegistry_Tests
{
    private const string ResourceName = "example_resource";
    private const string OtherResourceName = "other_resource";
    private const string DataSourceName = "example_data_source";
    private const string SharedName = "shared_name";

    private readonly ProtocolVersion _version;

    public ResourceRegistry_Tests(ProtocolVersion version)
    {
        _version = version;
    }

    private static ResourceRegistryRegistration Resource(string name) => new ResourceRegistryRegistration(name, typeof(ProtocolTestObject));

    private static DataSourceRegistryRegistration DataSource(string name) => new DataSourceRegistryRegistration(name, typeof(ProtocolTestObject));

    private static IReadOnlyList<string> AttributeNames(IEnumerable<string> names) => names.ToList();

    private RegistryView Build(IReadOnlyList<ResourceRegistryRegistration> resources, IReadOnlyList<DataSourceRegistryRegistration> dataSources)
    {
        TerraformAttributeResolver resolver = new();
        if (_version == ProtocolVersion.Tfplugin5)
        {
            Tfplugin5SchemaBuilder builder = new(NullLogger<Tfplugin5SchemaBuilder>.Instance, new Tfplugin5TypeBuilder(), resolver);
            Tfplugin5Registry registry = new(builder, resources, dataSources);
            return new RegistryView(
                registry.Types,
                registry.DataTypes,
                registry.Schemas.ToDictionary(pair => pair.Key, pair => AttributeNames(pair.Value.Block.Attributes.Select(attribute => attribute.Name))),
                registry.DataSchemas.ToDictionary(pair => pair.Key, pair => AttributeNames(pair.Value.Block.Attributes.Select(attribute => attribute.Name))));
        }

        Tfplugin6SchemaBuilder builder6 = new(NullLogger<Tfplugin6SchemaBuilder>.Instance, new Tfplugin6TypeBuilder(), resolver);
        Tfplugin6Registry registry6 = new(builder6, resources, dataSources);
        return new RegistryView(
            registry6.Types,
            registry6.DataTypes,
            registry6.Schemas.ToDictionary(pair => pair.Key, pair => AttributeNames(pair.Value.Block.Attributes.Select(attribute => attribute.Name))),
            registry6.DataSchemas.ToDictionary(pair => pair.Key, pair => AttributeNames(pair.Value.Block.Attributes.Select(attribute => attribute.Name))));
    }

    [Test]
    public void Constructor_WithNoRegistrations_CreatesAnEmptyRegistry()
    {
        RegistryView registry = Build(Array.Empty<ResourceRegistryRegistration>(), Array.Empty<DataSourceRegistryRegistration>());

        Assert.That(registry.ResourceTypes, Is.Empty);
        Assert.That(registry.DataSourceTypes, Is.Empty);
        Assert.That(registry.ResourceAttributes, Is.Empty);
        Assert.That(registry.DataSourceAttributes, Is.Empty);
    }

    [Test]
    public void Constructor_WithAResourceAndADataSource_RegistersTheirTypesAndSchemasSeparately()
    {
        RegistryView registry = Build(new[] { Resource(ResourceName) }, new[] { DataSource(DataSourceName) });

        Assert.That(registry.ResourceTypes.Keys, Is.EqualTo(new[] { ResourceName }));
        Assert.That(registry.DataSourceTypes.Keys, Is.EqualTo(new[] { DataSourceName }));
        Assert.That(registry.ResourceTypes[ResourceName], Is.EqualTo(typeof(ProtocolTestObject)));
        Assert.That(registry.DataSourceTypes[DataSourceName], Is.EqualTo(typeof(ProtocolTestObject)));
    }

    [Test]
    public void Constructor_BuildsTheSchemaOfEachRegisteredType()
    {
        RegistryView registry = Build(new[] { Resource(ResourceName) }, new[] { DataSource(DataSourceName) });

        Assert.That(registry.ResourceAttributes[ResourceName], Is.EquivalentTo(new[] { ProtocolTestData.IdAttribute, ProtocolTestData.NameAttribute }));
        Assert.That(registry.DataSourceAttributes[DataSourceName], Is.EquivalentTo(new[] { ProtocolTestData.IdAttribute, ProtocolTestData.NameAttribute }));
    }

    [Test]
    public void Constructor_WithTwoNamesForTheSameType_RegistersBoth()
    {
        RegistryView registry = Build(new[] { Resource(ResourceName), Resource(OtherResourceName) }, Array.Empty<DataSourceRegistryRegistration>());

        Assert.That(registry.ResourceTypes.Keys, Is.EquivalentTo(new[] { ResourceName, OtherResourceName }));
    }

    [Test]
    public void Constructor_WithAResourceAndADataSourceOfTheSameName_RegistersBothBecauseTheyAreKeptApart()
    {
        RegistryView registry = Build(new[] { Resource(SharedName) }, new[] { DataSource(SharedName) });

        Assert.That(registry.ResourceTypes.Keys, Is.EqualTo(new[] { SharedName }));
        Assert.That(registry.DataSourceTypes.Keys, Is.EqualTo(new[] { SharedName }));
    }

    [Test]
    public void Constructor_WithTheSameResourceNameTwice_ThrowsAnArgumentException()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Build(new[] { Resource(ResourceName), Resource(ResourceName) }, Array.Empty<DataSourceRegistryRegistration>()));

        Assert.That(exception.Message, Does.Contain("same key"));
    }

    [Test]
    public void Constructor_WithTheSameDataSourceNameTwice_ThrowsAnArgumentException()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Build(Array.Empty<ResourceRegistryRegistration>(), new[] { DataSource(DataSourceName), DataSource(DataSourceName) }));

        Assert.That(exception.Message, Does.Contain("same key"));
    }
}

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
