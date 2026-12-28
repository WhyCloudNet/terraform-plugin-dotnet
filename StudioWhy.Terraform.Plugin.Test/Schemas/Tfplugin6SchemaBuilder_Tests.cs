using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Testing;
using Tfplugin6SchemaBuilder = StudioWhy.Terraform.Plugin.Schemas.Tfplugin6.SchemaBuilder;
using Tfplugin6TypeBuilder = StudioWhy.Terraform.Plugin.Schemas.Types.Tfplugin6.TerraformTypeBuilder;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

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
        JsonNode nestedType = JsonNode.Parse(requiredObject.NestedType.ToString());
        JsonNode expectedNestedType = JsonNode.Parse("""
            {
              "attributes": [
                { "name": "required_string", "type": "InN0cmluZyI=", "required": true },
                { "name": "nested_int", "type": "Im51bWJlciI=", "optional": true }
              ],
              "nesting": "SINGLE"
            }
            """);
        Assert.That(JsonNode.DeepEquals(nestedType, expectedNestedType), Is.True);
        Assert.That(requiredObject.Description, Is.EqualTo("An object."));
        Assert.That((requiredObject.Optional, requiredObject.Required, requiredObject.Computed), Is.EqualTo((false, true, false)));
    }
}
