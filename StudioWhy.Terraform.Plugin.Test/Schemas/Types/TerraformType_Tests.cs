using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Schemas.Types;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Schemas.Types;

[TestFixture]
[Category(TestCategory.Unit)]
internal class TerraformType_Tests
{
    private static ImmutableDictionary<string, TerraformType> Attributes(params (string Name, TerraformType Type)[] attributes)
    {
        Dictionary<string, TerraformType> dictionary = new();
        foreach ((string name, TerraformType type) in attributes)
        {
            dictionary[name] = type;
        }

        return dictionary.ToImmutableDictionary();
    }

    [Test]
    public void ToJson_ForAPrimitive_ReturnsTheQuotedTypeName()
    {
        Assert.That(new TerraformType.TfString().ToJson(), Is.EqualTo("\"string\""));
        Assert.That(new TerraformType.TfNumber().ToJson(), Is.EqualTo("\"number\""));
        Assert.That(new TerraformType.TfBool().ToJson(), Is.EqualTo("\"bool\""));
    }

    [Test]
    public void ToJson_ForACollection_NamesTheKindAndTheElementType()
    {
        Assert.That(new TerraformType.TfList(new TerraformType.TfString()).ToJson(), Is.EqualTo("""["list","string"]"""));
        Assert.That(new TerraformType.TfSet(new TerraformType.TfNumber()).ToJson(), Is.EqualTo("""["set","number"]"""));
        Assert.That(new TerraformType.TfMap(new TerraformType.TfBool()).ToJson(), Is.EqualTo("""["map","bool"]"""));
    }

    [Test]
    public void ToJson_ForATuple_ListsTheElementTypesInOrder()
    {
        TerraformType.TfTuple tuple = new(ImmutableList.Create<TerraformType>(new TerraformType.TfString(), new TerraformType.TfNumber()));

        Assert.That(tuple.ToJson(), Is.EqualTo("""["tuple",["string","number"]]"""));
    }

    [Test]
    public void ToJson_ForAnObject_SortsTheAttributesAndTheOptionalNames()
    {
        TerraformType.TfObject obj = new(
            Attributes(("zeta", new TerraformType.TfString()), ("alpha", new TerraformType.TfNumber()), ("middle", new TerraformType.TfBool())),
            ImmutableHashSet.Create("zeta", "alpha"));

        Assert.That(obj.ToJson(), Is.EqualTo("""["object",{"alpha":"number","middle":"bool","zeta":"string"},["alpha","zeta"]]"""));
    }

    [Test]
    public void Constructor_ForAnObjectWithAnOptionalNameThatIsNotAnAttribute_Throws()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => new TerraformType.TfObject(
            Attributes(("alpha", new TerraformType.TfString())),
            ImmutableHashSet.Create("missing")));

        Assert.That(exception.ParamName, Is.EqualTo("optionalAttributes"));
    }

    [Test]
    public void Equals_ForTwoCollectionsOfTheSameElementType_ReturnsTrueWithTheSameHash()
    {
        Assert.That(new TerraformType.TfList(new TerraformType.TfString()), Is.EqualTo(new TerraformType.TfList(new TerraformType.TfString())));
        Assert.That(new TerraformType.TfList(new TerraformType.TfString()).GetHashCode(), Is.EqualTo(new TerraformType.TfList(new TerraformType.TfString()).GetHashCode()));
        Assert.That(new TerraformType.TfMap(new TerraformType.TfNumber()), Is.EqualTo(new TerraformType.TfMap(new TerraformType.TfNumber())));
    }

    [Test]
    public void Equals_ForCollectionsOfDifferentKindsOrElementTypes_ReturnsFalse()
    {
        Assert.That(new TerraformType.TfList(new TerraformType.TfString()), Is.Not.EqualTo(new TerraformType.TfList(new TerraformType.TfNumber())));
        Assert.That((TerraformType)new TerraformType.TfList(new TerraformType.TfString()), Is.Not.EqualTo(new TerraformType.TfSet(new TerraformType.TfString())));
    }

    [Test]
    public void Equals_ForTwoTuplesWithTheSameElements_ReturnsTrue()
    {
        TerraformType.TfTuple first = new(ImmutableList.Create<TerraformType>(new TerraformType.TfString(), new TerraformType.TfNumber()));
        TerraformType.TfTuple second = new(ImmutableList.Create<TerraformType>(new TerraformType.TfString(), new TerraformType.TfNumber()));

        Assert.That(first, Is.EqualTo(second));
        Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
    }

    [Test]
    public void Equals_ForTuplesOfDifferentLengthsOrElements_ReturnsFalse()
    {
        TerraformType.TfTuple one = new(ImmutableList.Create<TerraformType>(new TerraformType.TfString()));
        TerraformType.TfTuple two = new(ImmutableList.Create<TerraformType>(new TerraformType.TfString(), new TerraformType.TfNumber()));
        TerraformType.TfTuple other = new(ImmutableList.Create<TerraformType>(new TerraformType.TfBool()));

        Assert.That(one, Is.Not.EqualTo(two));
        Assert.That(one, Is.Not.EqualTo(other));
    }

    [Test]
    public void Equals_ForAnObjectWithDifferentAttributeTypes_ReturnsFalse()
    {
        TerraformType.TfObject first = new(Attributes(("a", new TerraformType.TfString())), ImmutableHashSet<string>.Empty);
        TerraformType.TfObject second = new(Attributes(("a", new TerraformType.TfNumber())), ImmutableHashSet<string>.Empty);

        Assert.That(first, Is.Not.EqualTo(second));
    }

    [Test]
    public void ObjectType_ForCollectionsAndObjects_ExposesTheValueType()
    {
        TerraformType.TfObject obj = new(Attributes(("a", new TerraformType.TfString())), ImmutableHashSet<string>.Empty);

        Assert.That(((ITerraformObjectType)obj).ValueType, Is.SameAs(obj));
        Assert.That(new TerraformType.TfMap(obj).ValueType, Is.SameAs(obj));
        Assert.That(new TerraformType.TfSet(obj).ValueType, Is.SameAs(obj));
        Assert.That(new TerraformType.TfList(obj).ValueType, Is.SameAs(obj));
    }

    [Test]
    public void Equals_ForTwoObjectsWithTheSameAttributesInADifferentOrder_ReturnsTrueWithTheSameHash()
    {
        TerraformType.TfObject first = new(
            Attributes(("a", new TerraformType.TfNumber()), ("b", new TerraformType.TfNumber()), ("c", new TerraformType.TfNumber())),
            ImmutableHashSet.Create("a", "b"));
        TerraformType.TfObject second = new(
            Attributes(("c", new TerraformType.TfNumber()), ("b", new TerraformType.TfNumber()), ("a", new TerraformType.TfNumber())),
            ImmutableHashSet.Create("b", "a"));

        Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
        Assert.That(first, Is.EqualTo(second));
    }

    [Test]
    public void Equals_ForTwoObjectsWithDifferentOptionalNames_ReturnsFalse()
    {
        TerraformType.TfObject first = new(
            Attributes(("a", new TerraformType.TfNumber()), ("b", new TerraformType.TfNumber()), ("c", new TerraformType.TfNumber())),
            ImmutableHashSet.Create("a", "b"));
        TerraformType.TfObject second = new(
            Attributes(("c", new TerraformType.TfNumber()), ("b", new TerraformType.TfNumber()), ("a", new TerraformType.TfNumber())),
            ImmutableHashSet.Create("a"));

        Assert.That(first, Is.Not.EqualTo(second));
    }
}
