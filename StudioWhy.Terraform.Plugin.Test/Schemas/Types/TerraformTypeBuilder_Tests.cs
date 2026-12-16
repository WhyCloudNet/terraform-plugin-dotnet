using System;
using System.Collections.Generic;
using MessagePack;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Schemas.Types;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Schemas.Types;

/// <summary>
/// Runs every case against the tfplugin5 and the tfplugin6 type builder.
/// </summary>
[TestFixture(typeof(StudioWhy.Terraform.Plugin.Schemas.Tfplugin5.TerraformTypeBuilder))]
[TestFixture(typeof(StudioWhy.Terraform.Plugin.Schemas.Types.Tfplugin6.TerraformTypeBuilder))]
[Category(TestCategory.Unit)]
internal class TerraformTypeBuilder_Tests<TBuilder>
    where TBuilder : ITerraformTypeBuilder, new()
{
    private const string StringJson = "\"string\"";
    private const string NumberJson = "\"number\"";
    private const string BoolJson = "\"bool\"";

    private ITerraformTypeBuilder _typeBuilder;

    [SetUp]
    public void Setup()
    {
        _typeBuilder = new TBuilder();
    }

    [TestCase(typeof(string), StringJson)]
    [TestCase(typeof(int), NumberJson)]
    [TestCase(typeof(bool), BoolJson)]
    [TestCase(typeof(float), NumberJson)]
    [TestCase(typeof(double), NumberJson)]
    [TestCase(typeof(ExampleColor), NumberJson)]
    public void GetTerraformType_ForAPrimitive_ReturnsItsTerraformType(Type inputType, string expectedJson)
    {
        Assert.That(_typeBuilder.GetTerraformType(inputType).ToJson(), Is.EqualTo(expectedJson));
    }

    [TestCase(typeof(int?), NumberJson)]
    [TestCase(typeof(bool?), BoolJson)]
    [TestCase(typeof(float?), NumberJson)]
    [TestCase(typeof(double?), NumberJson)]
    [TestCase(typeof(ExampleColor?), NumberJson)]
    public void GetTerraformType_ForANullableValueType_ReturnsTheTypeOfTheValue(Type inputType, string expectedJson)
    {
        Assert.That(_typeBuilder.GetTerraformType(inputType).ToJson(), Is.EqualTo(expectedJson));
    }

    [TestCase(typeof(Tuple<string>), """["tuple",["string"]]""")]
    [TestCase(typeof(Tuple<int, int>), """["tuple",["number","number"]]""")]
    [TestCase(typeof(Tuple<bool, bool, bool>), """["tuple",["bool","bool","bool"]]""")]
    [TestCase(typeof(Tuple<string, string, string, string>), """["tuple",["string","string","string","string"]]""")]
    [TestCase(typeof(Tuple<string, string, string, string, string>), """["tuple",["string","string","string","string","string"]]""")]
    [TestCase(typeof(Tuple<string, string, string, string, string, string>), """["tuple",["string","string","string","string","string","string"]]""")]
    [TestCase(typeof(Tuple<string, int, bool, string, int, bool, float>), """["tuple",["string","number","bool","string","number","bool","number"]]""")]
    [TestCase(typeof(Tuple<string, string, string, string, string, string, string, string>), """["tuple",["string","string","string","string","string","string","string","string"]]""")]
    [TestCase(typeof(Tuple<string, List<int>>), """["tuple",["string",["list","number"]]]""")]
    public void GetTerraformType_ForATuple_ReturnsATupleOfItsElements(Type inputType, string expectedJson)
    {
        Assert.That(_typeBuilder.GetTerraformType(inputType).ToJson(), Is.EqualTo(expectedJson));
    }

    [TestCase(typeof(List<string>), """["list","string"]""")]
    [TestCase(typeof(List<int>), """["list","number"]""")]
    [TestCase(typeof(string[]), """["list","string"]""")]
    [TestCase(typeof(List<List<string>>), """["list",["list","string"]]""")]
    [TestCase(typeof(HashSet<string>), """["set","string"]""")]
    [TestCase(typeof(HashSet<int>), """["set","number"]""")]
    [TestCase(typeof(Dictionary<string, string>), """["map","string"]""")]
    [TestCase(typeof(Dictionary<string, int>), """["map","number"]""")]
    [TestCase(typeof(Dictionary<string, List<int>>), """["map",["list","number"]]""")]
    [TestCase(typeof(List<Dictionary<string, bool>>), """["list",["map","bool"]]""")]
    public void GetTerraformType_ForACollection_ReturnsAListSetOrMapOfItsElements(Type inputType, string expectedJson)
    {
        Assert.That(_typeBuilder.GetTerraformType(inputType).ToJson(), Is.EqualTo(expectedJson));
    }

    [TestCase(typeof(TestObjectWithOptionalAttributes), """["object",{"nested_int":"number","required_string":"string"},["nested_int"]]""")]
    [TestCase(typeof(TestObjectNoOptionalAttributes), """["object",{"required_string":"string"},[]]""")]
    [TestCase(typeof(TestObjectWithEveryOptionalKind), """["object",{"count":"number","enabled":"bool","name":"string","note":"string"},["name","note"]]""")]
    public void GetTerraformType_ForAnObject_MarksTheOptionalAttributes(Type inputType, string expectedJson)
    {
        Assert.That(_typeBuilder.GetTerraformType(inputType).ToJson(), Is.EqualTo(expectedJson));
    }

    [Test]
    public void GetTerraformType_ForAnObjectWithAnIgnoredMember_LeavesTheMemberOut()
    {
        string json = _typeBuilder.GetTerraformType(typeof(TestObjectWithIgnoredMember)).ToJson();

        Assert.That(json, Is.EqualTo("""["object",{"kept":"string"},["kept"]]"""));
    }

    [Test]
    public void GetTerraformType_ForAnObjectWithANestedObject_NestsTheObjectType()
    {
        string json = _typeBuilder.GetTerraformType(typeof(TestObjectWithNestedObject)).ToJson();

        Assert.That(json, Is.EqualTo("""["object",{"inner":["object",{"required_string":"string"},[]],"title":"string"},["inner","title"]]"""));
    }

    [TestCase(typeof(List<TestObjectNoOptionalAttributes>), """["list",["object",{"required_string":"string"},[]]]""")]
    [TestCase(typeof(HashSet<TestObjectNoOptionalAttributes>), """["set",["object",{"required_string":"string"},[]]]""")]
    [TestCase(typeof(Dictionary<string, TestObjectNoOptionalAttributes>), """["map",["object",{"required_string":"string"},[]]]""")]
    public void GetTerraformType_ForACollectionOfObjects_ReturnsTheCollectionOfTheObjectType(Type inputType, string expectedJson)
    {
        Assert.That(_typeBuilder.GetTerraformType(inputType).ToJson(), Is.EqualTo(expectedJson));
    }

    [Test]
    public void GetTerraformType_ForAnObjectWithoutTheMessagePackObjectAttribute_Throws()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => _typeBuilder.GetTerraformType(typeof(TestMissingAttrObjectResource)));

        Assert.That(exception?.Message, Does.Contain(nameof(MessagePackObjectAttribute)));
        Assert.That(exception?.Message, Does.Contain(nameof(TestMissingAttrObject)));
    }

    [Test]
    public void GetTerraformType_ForAPropertyWithoutAKey_Throws()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => _typeBuilder.GetTerraformType(typeof(TestObjectWithoutKey)));

        Assert.That(exception?.Message, Does.Contain(nameof(KeyAttribute)));
        Assert.That(exception?.Message, Does.Contain(nameof(TestObjectWithoutKey.Unkeyed)));
    }

    // Characterizes today's behavior, not the intended contract: DateTime and Guid are not mapped to a Terraform type,
    // so the builder treats them as objects. A property of these types needs a TerraformTypeOverride; see the v6 tests below.
    [TestCase(typeof(DateTime))]
    [TestCase(typeof(Guid))]
    [TestCase(typeof(DateTime?))]
    [TestCase(typeof(Guid?))]
    public void GetTerraformType_ForADateTimeOrGuid_ThrowsBecauseItIsNotMappedToATerraformType(Type inputType)
    {
        Assert.Throws<InvalidOperationException>(() => _typeBuilder.GetTerraformType(inputType));
    }
}
