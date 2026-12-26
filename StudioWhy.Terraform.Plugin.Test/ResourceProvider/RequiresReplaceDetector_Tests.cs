using System;
using System.Collections.Generic;
using System.Reflection;
using MessagePack;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;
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
    private const string FirstKey = "env";
    private const string SecondKey = "tier";
    private const string FirstValue = "prod";
    private const string SecondValue = "dev";
    private const string FirstCidr = "10.0.0.0/16";
    private const string SecondCidr = "10.1.0.0/16";
    private const string NetworkName = "main";
    private const string FirstOpaqueText = "first";
    private const string FirstZoneName = "zone-a";
    private const string SecondZoneName = "zone-b";
    private const string ThirdZoneName = "zone-c";
    private const string SecondOpaqueText = "second";
    private const int FirstSize = 10;
    private const int SecondSize = 20;

    private RequiresReplaceDetector<ReplaceTestObject> _detector;

    private static ReplaceTestObject Object(string region = FirstRegion, string[] tags = null, int? zone = null, int? size = null)
    {
        return new ReplaceTestObject { Region = region, Tags = tags, Zone = zone, Size = size };
    }

    private static Dictionary<string, string> Map(params string[] keysAndValues)
    {
        Dictionary<string, string> map = new();
        for (int index = 0; index < keysAndValues.Length; index += 2)
        {
            map.Add(keysAndValues[index], keysAndValues[index + 1]);
        }

        return map;
    }

    private static WrappedValue<Dictionary<string, string>> Wrap(Dictionary<string, string> map)
    {
        return new WrappedValue<Dictionary<string, string>>(map);
    }

    private static ReplaceNetwork Network(string cidr)
    {
        return new ReplaceNetwork { Name = NetworkName, Cidr = cidr };
    }

    [SetUp]
    public void SetUp()
    {
        _detector = new RequiresReplaceDetector<ReplaceTestObject>(new TerraformAttributeResolver(), new DefaultDynamicValueSerializer(new MessagePackFormatterFactory[] { new WrappedValueFormatterFactory() }));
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
    public void GetAttributesToReplace_WhenAWrappedMapHasTheSameContentInANewInstance_ReturnsNothing()
    {
        ReplaceTestObject prior = new() { Labels = Wrap(Map(FirstKey, FirstValue, SecondKey, SecondValue)) };
        ReplaceTestObject planned = new() { Labels = Wrap(Map(FirstKey, FirstValue, SecondKey, SecondValue)) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedMapHasTheSameEntriesInAnotherOrder_ReturnsNothing()
    {
        ReplaceTestObject prior = new() { Labels = Wrap(Map(FirstKey, FirstValue, SecondKey, SecondValue)) };
        ReplaceTestObject planned = new() { Labels = Wrap(Map(SecondKey, SecondValue, FirstKey, FirstValue)) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedMapGainsAKey_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { Labels = Wrap(Map(FirstKey, FirstValue)) };
        ReplaceTestObject planned = new() { Labels = Wrap(Map(FirstKey, FirstValue, SecondKey, SecondValue)) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.LabelsKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedMapLosesAKey_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { Labels = Wrap(Map(FirstKey, FirstValue, SecondKey, SecondValue)) };
        ReplaceTestObject planned = new() { Labels = Wrap(Map(FirstKey, FirstValue)) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.LabelsKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedMapChangesAValue_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { Labels = Wrap(Map(FirstKey, FirstValue)) };
        ReplaceTestObject planned = new() { Labels = Wrap(Map(FirstKey, SecondValue)) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.LabelsKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedMapChangesAKeyAndKeepsItsValue_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { Labels = Wrap(Map(FirstKey, FirstValue)) };
        ReplaceTestObject planned = new() { Labels = Wrap(Map(SecondKey, FirstValue)) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.LabelsKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedMapIsSetOrCleared_ReturnsItsKey()
    {
        ReplaceTestObject withMap = new() { Labels = Wrap(Map(FirstKey, FirstValue)) };
        ReplaceTestObject withoutMap = new();

        Assert.That(_detector.GetAttributesToReplace(withoutMap, withMap), Is.EqualTo(new[] { ReplaceTestObject.LabelsKey }));
        Assert.That(_detector.GetAttributesToReplace(withMap, withoutMap), Is.EqualTo(new[] { ReplaceTestObject.LabelsKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenTwoWrappedMapsAreEmpty_ReturnsNothing()
    {
        ReplaceTestObject prior = new() { Labels = Wrap(Map()) };
        ReplaceTestObject planned = new() { Labels = Wrap(Map()) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedListHasTheSameContentInANewInstance_ReturnsNothing()
    {
        ReplaceTestObject prior = new() { Names = new WrappedValue<string[]>(new[] { FirstTag, SecondTag }) };
        ReplaceTestObject planned = new() { Names = new WrappedValue<string[]>(new[] { FirstTag, SecondTag }) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedListChangesAnItem_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { Names = new WrappedValue<string[]>(new[] { FirstTag, SecondTag }) };
        ReplaceTestObject planned = new() { Names = new WrappedValue<string[]>(new[] { FirstTag, FirstTag }) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.NamesKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedListIsReordered_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { Names = new WrappedValue<string[]>(new[] { FirstTag, SecondTag }) };
        ReplaceTestObject planned = new() { Names = new WrappedValue<string[]>(new[] { SecondTag, FirstTag }) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.NamesKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedNestedObjectHasTheSameContentInANewInstance_ReturnsNothing()
    {
        ReplaceTestObject prior = new() { Network = new WrappedValue<ReplaceNetwork>(Network(FirstCidr)) };
        ReplaceTestObject planned = new() { Network = new WrappedValue<ReplaceNetwork>(Network(FirstCidr)) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedNestedObjectChangesAField_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { Network = new WrappedValue<ReplaceNetwork>(Network(FirstCidr)) };
        ReplaceTestObject planned = new() { Network = new WrappedValue<ReplaceNetwork>(Network(SecondCidr)) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.NetworkKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenASetHasTheSameElementsInAnotherOrder_ReturnsNothing()
    {
        ReplaceTestObject prior = new() { Zones = new HashSet<string> { FirstZoneName, SecondZoneName, ThirdZoneName } };
        ReplaceTestObject planned = new() { Zones = new HashSet<string> { ThirdZoneName, FirstZoneName, SecondZoneName } };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenASetHasADifferentElement_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { Zones = new HashSet<string> { FirstZoneName, SecondZoneName } };
        ReplaceTestObject planned = new() { Zones = new HashSet<string> { SecondZoneName, ThirdZoneName } };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.ZonesKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenASetGainsAnElement_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { Zones = new HashSet<string> { FirstZoneName } };
        ReplaceTestObject planned = new() { Zones = new HashSet<string> { FirstZoneName, SecondZoneName } };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.ZonesKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedSetHasTheSameElementsInAnotherOrder_ReturnsNothing()
    {
        ReplaceTestObject prior = new() { WrappedZones = new WrappedValue<HashSet<string>>(new HashSet<string> { FirstZoneName, SecondZoneName }) };
        ReplaceTestObject planned = new() { WrappedZones = new WrappedValue<HashSet<string>>(new HashSet<string> { SecondZoneName, FirstZoneName }) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenAWrappedSetHasADifferentElement_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { WrappedZones = new WrappedValue<HashSet<string>>(new HashSet<string> { FirstZoneName, SecondZoneName }) };
        ReplaceTestObject planned = new() { WrappedZones = new WrappedValue<HashSet<string>>(new HashSet<string> { FirstZoneName, ThirdZoneName }) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.WrappedZonesKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenAListHasTheSameItemsInAnotherOrder_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { Tags = new[] { FirstTag, SecondTag } };
        ReplaceTestObject planned = new() { Tags = new[] { SecondTag, FirstTag } };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.TagsKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenATypeWithoutATypeLevelFormatterHasAnEqualValue_ReturnsNothing()
    {
        ReplaceTestObject prior = new() { Opaque = new OpaqueValue(FirstOpaqueText) };
        ReplaceTestObject planned = new() { Opaque = new OpaqueValue(FirstOpaqueText) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenATypeWithoutATypeLevelFormatterChanges_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { Opaque = new OpaqueValue(FirstOpaqueText) };
        ReplaceTestObject planned = new() { Opaque = new OpaqueValue(SecondOpaqueText) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.OpaqueKey }));
    }

    [Test]
    public void GetAttributesToReplace_WhenAPlainMapHasTheSameEntriesInAnotherOrder_ReturnsNothing()
    {
        ReplaceTestObject prior = new() { Metadata = Map(FirstKey, FirstValue, SecondKey, SecondValue) };
        ReplaceTestObject planned = new() { Metadata = Map(SecondKey, SecondValue, FirstKey, FirstValue) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.Empty);
    }

    [Test]
    public void GetAttributesToReplace_WhenAPlainMapChangesAValue_ReturnsItsKey()
    {
        ReplaceTestObject prior = new() { Metadata = Map(FirstKey, FirstValue) };
        ReplaceTestObject planned = new() { Metadata = Map(FirstKey, SecondValue) };

        IReadOnlyList<string> names = _detector.GetAttributesToReplace(prior, planned);

        Assert.That(names, Is.EqualTo(new[] { ReplaceTestObject.MetadataKey }));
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
