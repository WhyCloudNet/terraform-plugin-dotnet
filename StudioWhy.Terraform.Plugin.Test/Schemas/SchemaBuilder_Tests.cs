using System;
using System.Collections.Generic;
using System.Linq;
using MessagePack;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Testing;
using Tfplugin5SchemaBuilder = StudioWhy.Terraform.Plugin.Schemas.Tfplugin5.SchemaBuilder;
using Tfplugin5TypeBuilder = StudioWhy.Terraform.Plugin.Schemas.Tfplugin5.TerraformTypeBuilder;
using Tfplugin6SchemaBuilder = StudioWhy.Terraform.Plugin.Schemas.Tfplugin6.SchemaBuilder;
using Tfplugin6TypeBuilder = StudioWhy.Terraform.Plugin.Schemas.Types.Tfplugin6.TerraformTypeBuilder;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

/// <summary>
/// One attribute of a schema, the same for tfplugin5 and tfplugin6.
/// </summary>
internal record SchemaAttributeInfo(string Name, string TypeJson, string Description, bool Required, bool Optional, bool Computed, bool Sensitive, bool Deprecated);

/// <summary>
/// The top level of a schema, the same for tfplugin5 and tfplugin6.
/// </summary>
internal record SchemaInfo(long Version, IReadOnlyList<SchemaAttributeInfo> Attributes)
{
    public SchemaAttributeInfo Attribute(string name) => Attributes.Single(x => x.Name == name);
}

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

/// <summary>
/// Only tfplugin6 describes an object as a nested type.
/// </summary>
[TestFixture]
[Category(TestCategory.Unit)]
internal class Tfplugin6SchemaBuilder_Tests
{
    private Tfplugin6SchemaBuilder _builder;

    [SetUp]
    public void Setup()
    {
        _builder = new Tfplugin6SchemaBuilder(new TypedLogger<Tfplugin6SchemaBuilder>(new ListLogger()), new Tfplugin6TypeBuilder(), new TerraformAttributeResolver());
    }

    private Tfplugin6.Schema.Types.Attribute Attribute(string name)
    {
        return _builder.BuildSchema(typeof(NestedSchemaExample)).Block.Attributes.Single(x => x.Name == name);
    }

    [Test]
    public void BuildSchema_ForAnObject_ReturnsANestedTypeWithTheSingleNestingMode()
    {
        Tfplugin6.Schema.Types.Attribute attribute = Attribute("single");

        Assert.That(attribute.NestedType.Nesting, Is.EqualTo(Tfplugin6.Schema.Types.Object.Types.NestingMode.Single));
        Assert.That(attribute.Type, Is.Empty);
    }

    [Test]
    public void BuildSchema_ForANestedObject_ListsTheInnerAttributesWithTheirFlags()
    {
        Tfplugin6.Schema.Types.Object nested = Attribute("single").NestedType;

        Assert.That(nested.Attributes.Select(x => (x.Name, x.Required, x.Optional)).OrderBy(x => x.Name), Is.EqualTo(new[] { ("nested_int", false, true), ("required_string", true, false) }));
    }

    [Test]
    public void BuildSchema_ForAListOfPrimitives_StaysATypeWithoutANestedType()
    {
        Tfplugin6.Schema.Types.Attribute attribute = Attribute("names");

        Assert.That(attribute.NestedType, Is.Null);
        Assert.That(attribute.Type.ToStringUtf8(), Is.EqualTo("""["list","string"]"""));
    }

    [Test]
    public void BuildSchema_ForAPropertyWithATypeOverride_UsesTheOverrideType()
    {
        Tfplugin6.Schema.Types.Attribute attribute = Attribute("overridden");

        Assert.That(attribute.Type.ToStringUtf8(), Is.EqualTo("\"string\""));
        Assert.That(attribute.NestedType, Is.Null);
    }

    // Characterizes a bug, not the intended contract: the schema builder reads the properties of the collection type
    // (List`1.Capacity and so on) instead of those of its element type, so a list, set or map of objects cannot be described.
    [TestCase(typeof(ListOfObjectsSchemaExample))]
    [TestCase(typeof(SetOfObjectsSchemaExample))]
    [TestCase(typeof(MapOfObjectsSchemaExample))]
    public void BuildSchema_ForACollectionOfObjects_ThrowsBecauseItReadsTheCollectionTypeInsteadOfTheElementType(Type type)
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => _builder.BuildSchema(type));

        Assert.That(exception.Message, Does.StartWith("Missing KeyAttribute on"));
    }

    [Test]
    public void BuildSchema_ForTheTestResource_ListsEveryAttributeWithItsTypeDescriptionAndFlags()
    {
        Tfplugin6.Schema schema = _builder.BuildSchema(typeof(TestResource));

        Assert.That(schema.Block, Is.Not.Null);
        IList<Tfplugin6.Schema.Types.Attribute> attributes = schema.Block.Attributes;
        Assert.That(attributes, Has.Count.EqualTo(15));

        Tfplugin6.Schema.Types.Attribute id = attributes.Single(x => x.Name == "id");
        Assert.That(id.Type.ToStringUtf8(), Is.EqualTo("\"string\""));
        Assert.That(id.Description, Is.EqualTo("Unique ID for this resource."));
        Assert.That((id.Optional, id.Required, id.Computed), Is.EqualTo((true, false, true)));

        Tfplugin6.Schema.Types.Attribute requiredString = attributes.Single(x => x.Name == "required_string");
        Assert.That(requiredString.Type.ToStringUtf8(), Is.EqualTo("\"string\""));
        Assert.That(requiredString.Description, Is.EqualTo("This is required."));
        Assert.That((requiredString.Optional, requiredString.Required, requiredString.Computed), Is.EqualTo((false, true, false)));

        Tfplugin6.Schema.Types.Attribute requiredInt = attributes.Single(x => x.Name == "required_int");
        Assert.That(requiredInt.Type.ToStringUtf8(), Is.EqualTo("\"number\""));
        Assert.That(requiredInt.Description, Is.EqualTo("This is required."));
        Assert.That((requiredInt.Optional, requiredInt.Required, requiredInt.Computed), Is.EqualTo((false, true, false)));

        Tfplugin6.Schema.Types.Attribute requiredObject = attributes.Single(x => x.Name == "object_1");
        Assert.That(
            requiredObject.NestedType.ToString(),
            Is.EqualTo("""{ "attributes": [ { "name": "required_string", "type": "InN0cmluZyI=", "required": true }, { "name": "nested_int", "type": "Im51bWJlciI=", "optional": true } ], "nesting": "SINGLE" }"""));
        Assert.That(requiredObject.Description, Is.EqualTo("An object."));
        Assert.That((requiredObject.Optional, requiredObject.Required, requiredObject.Computed), Is.EqualTo((false, true, false)));
    }
}

/// <summary>
/// Which protocol version a fixture runs against.
/// </summary>
internal enum ProtocolVersion
{
    Tfplugin5,
    Tfplugin6,
}

internal sealed class ListLogger
{
    public List<string> Warnings { get; } = new();
}

internal sealed class TypedLogger<T> : ILogger<T>
{
    private readonly ListLogger _inner;

    public TypedLogger(ListLogger inner)
    {
        _inner = inner;
    }

    public IDisposable BeginScope<TState>(TState state)
        where TState : notnull
    {
        return new NoScope();
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return true;
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
    {
        if (logLevel == LogLevel.Warning)
        {
            _inner.Warnings.Add(formatter(state, exception));
        }
    }

    private sealed class NoScope : IDisposable
    {
        public void Dispose()
        {
        }
    }
}

[SchemaVersion(4)]
[MessagePackObject]
internal class VersionedSchemaExample
{
    [Key("described")]
    [System.ComponentModel.Description("A described attribute.")]
    public string Described { get; set; }

    [Key("required_string")]
    [System.ComponentModel.Description("Required.")]
    [Required]
    public string RequiredString { get; set; }

    [Key("required_int")]
    [System.ComponentModel.Description("Required number.")]
    public int RequiredInt { get; set; }

    [Key("optional_int")]
    [System.ComponentModel.Description("Optional number.")]
    public int? OptionalInt { get; set; }

    [Key("computed_id")]
    [System.ComponentModel.Description("Computed by the provider.")]
    [Computed(typeof(ComputedStringValueFormatter))]
    public string ComputedId { get; set; }

    [Key("secret")]
    [System.ComponentModel.Description("A secret.")]
    [Sensitive]
    public string Secret { get; set; }

    [Key("old")]
    [System.ComponentModel.Description("No longer used.")]
    [Obsolete("Use described instead.")]
    public string Old { get; set; }

    [Key("ignored")]
    [System.ComponentModel.Description("Never in the schema.")]
    [IgnoreMember]
    public string Ignored { get; set; }
}

[MessagePackObject]
internal class UnversionedSchemaExample
{
    [Key("plain")]
    [System.ComponentModel.Description("Plain.")]
    public string Plain { get; set; }
}

[SchemaVersion(1)]
[MessagePackObject]
internal class UnkeyedSchemaExample
{
    [System.ComponentModel.Description("Has no key.")]
    public string Unkeyed { get; set; }
}

[SchemaVersion(1)]
[MessagePackObject]
internal class UndescribedSchemaExample
{
    [Key("plain")]
    public string Plain { get; set; }
}

[SchemaVersion(1)]
[MessagePackObject]
internal class CollectionSchemaExample
{
    [Key("names")]
    [System.ComponentModel.Description("A list.")]
    public List<string> Names { get; set; }

    [Key("tags")]
    [System.ComponentModel.Description("A set.")]
    public HashSet<string> Tags { get; set; }

    [Key("limits")]
    [System.ComponentModel.Description("A map.")]
    public Dictionary<string, int> Limits { get; set; }

    [Key("pair")]
    [System.ComponentModel.Description("A tuple.")]
    public Tuple<int, string> Pair { get; set; }
}

[SchemaVersion(1)]
[MessagePackObject]
internal class NestedSchemaExample
{
    [Key("single")]
    [System.ComponentModel.Description("One object.")]
    public TestObjectWithOptionalAttributes Single { get; set; }

    [Key("names")]
    [System.ComponentModel.Description("A list of strings.")]
    public List<string> Names { get; set; }

    [Key("overridden")]
    [System.ComponentModel.Description("Overridden to a string.")]
    [TerraformTypeOverride(typeof(string), typeof(ComputedStringValueFormatter))]
    public TestObjectNoOptionalAttributes Overridden { get; set; }
}

[SchemaVersion(1)]
[MessagePackObject]
internal class ListOfObjectsSchemaExample
{
    [Key("items")]
    [System.ComponentModel.Description("A list of objects.")]
    public List<TestObjectWithOptionalAttributes> Items { get; set; }
}

[SchemaVersion(1)]
[MessagePackObject]
internal class SetOfObjectsSchemaExample
{
    [Key("items")]
    [System.ComponentModel.Description("A set of objects.")]
    public HashSet<TestObjectWithOptionalAttributes> Items { get; set; }
}

[SchemaVersion(1)]
[MessagePackObject]
internal class MapOfObjectsSchemaExample
{
    [Key("items")]
    [System.ComponentModel.Description("A map of objects.")]
    public Dictionary<string, TestObjectWithOptionalAttributes> Items { get; set; }
}
