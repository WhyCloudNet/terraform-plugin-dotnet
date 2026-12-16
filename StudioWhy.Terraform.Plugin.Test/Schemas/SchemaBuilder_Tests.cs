using System;
using System.Linq;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Testing;
using Tfplugin5SchemaBuilder = StudioWhy.Terraform.Plugin.Schemas.Tfplugin5.SchemaBuilder;
using Tfplugin5TypeBuilder = StudioWhy.Terraform.Plugin.Schemas.Tfplugin5.TerraformTypeBuilder;
using Tfplugin6SchemaBuilder = StudioWhy.Terraform.Plugin.Schemas.Tfplugin6.SchemaBuilder;
using Tfplugin6TypeBuilder = StudioWhy.Terraform.Plugin.Schemas.Types.Tfplugin6.TerraformTypeBuilder;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

/// <summary>
/// Builds the same example types through the tfplugin5 and the tfplugin6 schema builder.
/// </summary>
[TestFixture(ProtocolVersion.Tfplugin5)]
[TestFixture(ProtocolVersion.Tfplugin6)]
[Category(TestCategory.Unit)]
internal class SchemaBuilder_Tests
{
    private const long ExampleSchemaVersion = 4;
    private const string DescribedKey = "described";
    private const string DescribedText = "A described attribute.";

    private readonly ProtocolVersion _version;
    private ListLogger _logger;

    public SchemaBuilder_Tests(ProtocolVersion version)
    {
        _version = version;
    }

    [SetUp]
    public void Setup()
    {
        _logger = new ListLogger();
    }

    private SchemaInfo Build(Type type)
    {
        TerraformAttributeResolver resolver = new();
        if (_version == ProtocolVersion.Tfplugin5)
        {
            Tfplugin5SchemaBuilder builder = new(new TypedLogger<Tfplugin5SchemaBuilder>(_logger), new Tfplugin5TypeBuilder(), resolver);
            Tfplugin5.Schema schema = builder.BuildSchema(type);
            return new SchemaInfo(
                schema.Version,
                schema.Block.Attributes.Select(x => new SchemaAttributeInfo(x.Name, x.Type.ToStringUtf8(), x.Description, x.Required, x.Optional, x.Computed, x.Sensitive, x.Deprecated)).ToList());
        }

        Tfplugin6SchemaBuilder builder6 = new(new TypedLogger<Tfplugin6SchemaBuilder>(_logger), new Tfplugin6TypeBuilder(), resolver);
        Tfplugin6.Schema schema6 = builder6.BuildSchema(type);
        return new SchemaInfo(
            schema6.Version,
            schema6.Block.Attributes.Select(x => new SchemaAttributeInfo(x.Name, x.Type.ToStringUtf8(), x.Description, x.Required, x.Optional, x.Computed, x.Sensitive, x.Deprecated)).ToList());
    }

    [Test]
    public void BuildSchema_ForATypeWithASchemaVersion_ReturnsTheVersionWithoutWarning()
    {
        SchemaInfo schema = Build(typeof(VersionedSchemaExample));

        Assert.That(schema.Version, Is.EqualTo(ExampleSchemaVersion));
        Assert.That(_logger.Warnings, Is.Empty);
    }

    [Test]
    public void BuildSchema_ForATypeWithoutASchemaVersion_ReturnsVersionZeroAndLogsAWarning()
    {
        SchemaInfo schema = Build(typeof(UnversionedSchemaExample));

        Assert.That(schema.Version, Is.EqualTo(0));
        Assert.That(_logger.Warnings, Has.Count.EqualTo(1));
        Assert.That(_logger.Warnings[0], Does.Contain(nameof(UnversionedSchemaExample)));
    }

    [Test]
    public void BuildSchema_ForADescribedAttribute_ReturnsTheKeyTypeAndDescription()
    {
        SchemaAttributeInfo attribute = Build(typeof(VersionedSchemaExample)).Attribute(DescribedKey);

        Assert.That((attribute.TypeJson, attribute.Description), Is.EqualTo(("\"string\"", DescribedText)));
    }

    [Test]
    public void BuildSchema_ForARequiredAttribute_IsRequiredAndNotOptional()
    {
        SchemaAttributeInfo attribute = Build(typeof(VersionedSchemaExample)).Attribute("required_string");

        Assert.That((attribute.Required, attribute.Optional, attribute.Computed), Is.EqualTo((true, false, false)));
    }

    [Test]
    public void BuildSchema_ForANonNullableValueType_IsRequired()
    {
        SchemaAttributeInfo attribute = Build(typeof(VersionedSchemaExample)).Attribute("required_int");

        Assert.That((attribute.TypeJson, attribute.Required, attribute.Optional), Is.EqualTo(("\"number\"", true, false)));
    }

    [Test]
    public void BuildSchema_ForANullableValueType_IsOptional()
    {
        SchemaAttributeInfo attribute = Build(typeof(VersionedSchemaExample)).Attribute("optional_int");

        Assert.That((attribute.TypeJson, attribute.Required, attribute.Optional), Is.EqualTo(("\"number\"", false, true)));
    }

    [Test]
    public void BuildSchema_ForAComputedAttribute_IsComputedAndOptional()
    {
        SchemaAttributeInfo attribute = Build(typeof(VersionedSchemaExample)).Attribute("computed_id");

        Assert.That((attribute.Computed, attribute.Optional, attribute.Required), Is.EqualTo((true, true, false)));
    }

    [Test]
    public void BuildSchema_ForASensitiveAttribute_IsSensitive()
    {
        SchemaInfo schema = Build(typeof(VersionedSchemaExample));

        Assert.That(schema.Attribute("secret").Sensitive, Is.True);
        Assert.That(schema.Attribute(DescribedKey).Sensitive, Is.False);
    }

    [Test]
    public void BuildSchema_ForAnObsoleteAttribute_IsDeprecated()
    {
        SchemaInfo schema = Build(typeof(VersionedSchemaExample));

        Assert.That(schema.Attribute("old").Deprecated, Is.True);
        Assert.That(schema.Attribute(DescribedKey).Deprecated, Is.False);
    }

    [Test]
    public void BuildSchema_ForAnIgnoredMember_LeavesItOut()
    {
        SchemaInfo schema = Build(typeof(VersionedSchemaExample));

        Assert.That(schema.Attributes.Select(x => x.Name), Does.Not.Contain("ignored"));
    }

    [Test]
    public void BuildSchema_ForCollectionAttributes_ReturnsTheirTypeJson()
    {
        SchemaInfo schema = Build(typeof(CollectionSchemaExample));

        Assert.That(schema.Attribute("names").TypeJson, Is.EqualTo("""["list","string"]"""));
        Assert.That(schema.Attribute("tags").TypeJson, Is.EqualTo("""["set","string"]"""));
        Assert.That(schema.Attribute("limits").TypeJson, Is.EqualTo("""["map","number"]"""));
        Assert.That(schema.Attribute("pair").TypeJson, Is.EqualTo("""["tuple",["number","string"]]"""));
    }

    [Test]
    public void BuildSchema_ForAPropertyWithoutAKey_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Build(typeof(UnkeyedSchemaExample)));
    }

    [Test]
    public void BuildSchema_ForAnAttributeWithoutADescription_Tfplugin6UsesAnEmptyDescription()
    {
        // Characterizes today's behavior, not the intended contract: tfplugin5 passes a null description to the protobuf
        // message and throws, tfplugin6 falls back to an empty one.
        if (_version == ProtocolVersion.Tfplugin5)
        {
            Assert.Throws<ArgumentNullException>(() => Build(typeof(UndescribedSchemaExample)));
            return;
        }

        Assert.That(Build(typeof(UndescribedSchemaExample)).Attribute("plain").Description, Is.EqualTo(string.Empty));
    }
}
