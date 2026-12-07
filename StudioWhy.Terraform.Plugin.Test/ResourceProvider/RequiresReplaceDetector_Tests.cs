using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

[TestFixture(TestOf = typeof(RequiresReplaceDetector<ReplaceTestObject>), Category = TestCategory.Unit)]
internal class RequiresReplaceDetector_Tests
{
    private const string FirstRegion = "eu-west";
    private const string SecondRegion = "us-east";
    private const string FirstTag = "blue";
    private const string SecondTag = "green";
    private const int FirstZone = 1;
    private const int SecondZone = 2;
    private const int FirstSize = 10;
    private const int SecondSize = 20;

    private RequiresReplaceDetector<ReplaceTestObject> _detector;

    private static ReplaceTestObject Object(string region = FirstRegion, string[] tags = null, int? zone = null, int? size = null)
    {
        return new ReplaceTestObject { Region = region, Tags = tags, Zone = zone, Size = size };
    }

    [SetUp]
    public void SetUp()
    {
        _detector = new RequiresReplaceDetector<ReplaceTestObject>(new TerraformAttributeResolver());
    }

    [Test]
    public void GetAttributesToReplace_WhenAMarkedValueChanges_ReturnsItsKey()
    {
        IReadOnlyList<string> names = _detector.GetAttributesToReplace(Object(FirstRegion), Object(SecondRegion));

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.RegionKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenNothingChanges_ReturnsNothing()
    {
        IReadOnlyList<string> names = _detector.GetAttributesToReplace(Object(FirstRegion, new[] { FirstTag }, FirstZone, FirstSize), Object(FirstRegion, new[] { FirstTag }, FirstZone, FirstSize));

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenOnlyAnUnmarkedValueChanges_ReturnsNothing()
    {
        IReadOnlyList<string> names = _detector.GetAttributesToReplace(Object(size: FirstSize), Object(size: SecondSize));

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenSeveralMarkedValuesChange_ReturnsTheirKeysInPropertyOrder()
    {
        IReadOnlyList<string> names = _detector.GetAttributesToReplace(
            Object(FirstRegion, new[] { FirstTag }, FirstZone),
            Object(SecondRegion, new[] { SecondTag }, SecondZone));

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.RegionKey, ReplaceTestObject.TagsKey, ReplaceTestObject.ZoneKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenAMarkedValueBecomesUnknown_ReturnsItsKey()
    {
        IReadOnlyList<string> names = _detector.GetAttributesToReplace(Object(FirstRegion), Object(region: null));

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.RegionKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenAMarkedValueIsNullBeforeAndAfter_ReturnsNothing()
    {
        IReadOnlyList<string> names = _detector.GetAttributesToReplace(Object(region: null), Object(region: null));

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenAListHasTheSameItemsInANewInstance_ReturnsNothing()
    {
        IReadOnlyList<string> names = _detector.GetAttributesToReplace(Object(tags: new[] { FirstTag, SecondTag }), Object(tags: new[] { FirstTag, SecondTag }));

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenAListItemChanges_ReturnsItsKey()
    {
        IReadOnlyList<string> names = _detector.GetAttributesToReplace(Object(tags: new[] { FirstTag }), Object(tags: new[] { SecondTag }));

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.TagsKey }));
    }

    [Test]
    public void GetAttributesToReplace_ForACreate_ReturnsNothing()
    {
        IReadOnlyList<string> names = _detector.GetAttributesToReplace(null, Object(SecondRegion));

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_ForADestroy_ReturnsNothing()
    {
        IReadOnlyList<string> names = _detector.GetAttributesToReplace(Object(FirstRegion), null);

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenAnIgnoredPropertyIsMarkedAndChanges_ReturnsNothing()
    {
        ReplaceTestObject prior = Object();
        prior.Ignored = FirstRegion;
        ReplaceTestObject planned = Object();
        planned.Ignored = SecondRegion;

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void IsRequiresReplace_ForAResolverWrittenBeforeTheMemberExisted_ReadsTheAttribute()
    {
        ITerraformAttributeResolver resolver = new ResolverWithoutRequiresReplace(new TerraformAttributeResolver());
        PropertyInfo marked = typeof(ReplaceTestObject).GetProperty(nameof(ReplaceTestObject.Region));
        PropertyInfo unmarked = typeof(ReplaceTestObject).GetProperty(nameof(ReplaceTestObject.Size));

        Assert.That(resolver.IsRequiresReplace(marked), Is.True);
        Assert.That(resolver.IsRequiresReplace(unmarked), Is.False);
    }

    /// <summary>
    /// A resolver that implements only the members the interface had before IsRequiresReplace was added.
    /// </summary>
    private sealed class ResolverWithoutRequiresReplace : ITerraformAttributeResolver
    {
        private readonly ITerraformAttributeResolver _inner;

        public ResolverWithoutRequiresReplace(ITerraformAttributeResolver inner)
        {
            _inner = inner;
        }

        public long? GetSchemaVersion(Type type) => _inner.GetSchemaVersion(type);

        public bool ShouldIgnore(PropertyInfo property) => _inner.ShouldIgnore(property);

        public string GetKey(PropertyInfo property) => _inner.GetKey(property);

        public string GetDescription(PropertyInfo property) => _inner.GetDescription(property);

        public bool IsRequired(PropertyInfo property) => _inner.IsRequired(property);

        public bool IsComputed(PropertyInfo property) => _inner.IsComputed(property);

        public bool? IsOptional(PropertyInfo property) => _inner.IsOptional(property);

        public bool IsSensitive(PropertyInfo property) => _inner.IsSensitive(property);

        public bool IsDeprecated(PropertyInfo property) => _inner.IsDeprecated(property);

        public Type GetTerraformTypeOverride(PropertyInfo property) => _inner.GetTerraformTypeOverride(property);
    }
}
