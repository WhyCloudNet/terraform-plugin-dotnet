using System;
using System.Reflection;
using MessagePack;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

[TestFixture]
[Category(TestCategory.Unit)]
internal class TerraformAttributeResolver_Tests
{
    private const long ExampleSchemaVersion = 3;
    private const string ExampleKey = "plain_key";
    private const string ExampleDescription = "A described property.";
    private const string ObsoletePropertyName = "Old";

    private TerraformAttributeResolver _resolver;

    [SetUp]
    public void Setup()
    {
        _resolver = new TerraformAttributeResolver();
    }

    private static PropertyInfo Property(string name)
    {
        return typeof(ResolverExample).GetProperty(name) ?? throw new InvalidOperationException($"Missing property {name}.");
    }

    [Test]
    public void GetSchemaVersion_ForATypeWithTheAttribute_ReturnsTheVersion()
    {
        Assert.That(_resolver.GetSchemaVersion(typeof(ResolverExample)), Is.EqualTo(ExampleSchemaVersion));
    }

    [Test]
    public void GetSchemaVersion_ForATypeWithoutTheAttribute_ReturnsNull()
    {
        Assert.That(_resolver.GetSchemaVersion(typeof(UnversionedExample)), Is.Null);
    }

    [Test]
    public void GetKey_ForAPropertyWithAKey_ReturnsTheKey()
    {
        Assert.That(_resolver.GetKey(Property(nameof(ResolverExample.Plain))), Is.EqualTo(ExampleKey));
    }

    [Test]
    public void GetKey_ForAPropertyWithoutAKey_ThrowsAndNamesTheProperty()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => _resolver.GetKey(Property(nameof(ResolverExample.Unkeyed))));

        Assert.That(exception.Message, Does.Contain(nameof(ResolverExample.Unkeyed)));
        Assert.That(exception.Message, Does.Contain(nameof(ResolverExample)));
    }

    [Test]
    public void GetDescription_ForADescribedProperty_ReturnsTheDescription()
    {
        Assert.That(_resolver.GetDescription(Property(nameof(ResolverExample.Plain))), Is.EqualTo(ExampleDescription));
    }

    [Test]
    public void GetDescription_ForAPropertyWithoutADescription_ReturnsNull()
    {
        Assert.That(_resolver.GetDescription(Property(nameof(ResolverExample.Computed))), Is.Null);
    }

    [TestCase(nameof(ResolverExample.Computed), true)]
    [TestCase(nameof(ResolverExample.Plain), false)]
    public void IsComputed_ForAProperty_FollowsTheComputedAttribute(string propertyName, bool expected)
    {
        Assert.That(_resolver.IsComputed(Property(propertyName)), Is.EqualTo(expected));
    }

    [TestCase(nameof(ResolverExample.Plain))]
    [TestCase(nameof(ResolverExample.Required))]
    [TestCase(nameof(ResolverExample.Computed))]
    public void IsOptional_ForAnyProperty_ReturnsNullSoTheSchemaBuilderDecides(string propertyName)
    {
        Assert.That(_resolver.IsOptional(Property(propertyName)), Is.Null);
    }

    [TestCase(nameof(ResolverExample.Required), true)]
    [TestCase(nameof(ResolverExample.RequiredInt), true)]
    [TestCase(nameof(ResolverExample.OptionalInt), false)]
    [TestCase(nameof(ResolverExample.Plain), false)]
    public void IsRequired_ForAProperty_IsTrueForTheAttributeOrANonNullableValueType(string propertyName, bool expected)
    {
        Assert.That(_resolver.IsRequired(Property(propertyName)), Is.EqualTo(expected));
    }

    [TestCase(nameof(ResolverExample.Ignored), true)]
    [TestCase(nameof(ResolverExample.Plain), false)]
    public void ShouldIgnore_ForAProperty_FollowsTheIgnoreMemberAttribute(string propertyName, bool expected)
    {
        Assert.That(_resolver.ShouldIgnore(Property(propertyName)), Is.EqualTo(expected));
    }

    [TestCase(nameof(ResolverExample.Secret), true)]
    [TestCase(nameof(ResolverExample.Plain), false)]
    public void IsSensitive_ForAProperty_FollowsTheSensitiveAttribute(string propertyName, bool expected)
    {
        Assert.That(_resolver.IsSensitive(Property(propertyName)), Is.EqualTo(expected));
    }

    [TestCase(ObsoletePropertyName, true)]
    [TestCase(nameof(ResolverExample.Plain), false)]
    public void IsDeprecated_ForAProperty_FollowsTheObsoleteAttribute(string propertyName, bool expected)
    {
        Assert.That(_resolver.IsDeprecated(Property(propertyName)), Is.EqualTo(expected));
    }

    [Test]
    public void GetTerraformTypeOverride_ForAPropertyWithAnOverride_ReturnsTheTerraformType()
    {
        Assert.That(_resolver.GetTerraformTypeOverride(Property(nameof(ResolverExample.Overridden))), Is.EqualTo(typeof(string)));
    }

    [Test]
    public void GetTerraformTypeOverride_ForAPropertyWithoutAnOverride_ReturnsNull()
    {
        Assert.That(_resolver.GetTerraformTypeOverride(Property(nameof(ResolverExample.Plain))), Is.Null);
    }

    // Without MessagePackObject: the MessagePack 4 source generator would refuse the member without a key at compile time,
    // and the resolver does not need the attribute.
    [SchemaVersion(ExampleSchemaVersion)]
    internal class ResolverExample
    {
        [Key(ExampleKey)]
        [System.ComponentModel.Description(ExampleDescription)]
        public string Plain { get; set; }

        public string Unkeyed { get; set; }

        [Key("required")]
        [Required]
        public string Required { get; set; }

        [Key("required_int")]
        public int RequiredInt { get; set; }

        [Key("optional_int")]
        public int? OptionalInt { get; set; }

        [Key("computed")]
        [Computed(typeof(ComputedStringValueFormatter))]
        public string Computed { get; set; }

        [IgnoreMember]
        public string Ignored { get; set; }

        [Key("secret")]
        [Sensitive]
        public string Secret { get; set; }

        [Key("old")]
        [Obsolete("Use plain instead.")]
        public string Old { get; set; }

        [Key("overridden")]
        [TerraformTypeOverride(typeof(ComputedStringValueFormatter), TerraformType = typeof(string))]
        public string Overridden { get; set; }
    }

    internal class UnversionedExample
    {
    }
}
