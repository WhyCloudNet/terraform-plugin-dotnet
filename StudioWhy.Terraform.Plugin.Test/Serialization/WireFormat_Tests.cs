using System;
using System.Collections.Generic;
using MessagePack;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Test.ResourceProvider;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Serialization;

/// <summary>
/// The expected bytes were written by MessagePack 2.5.307 before the move to MessagePack 4, through the same types, so these
/// tests show that the values Terraform sends and receives keep their wire format.
/// </summary>
[TestFixture(TestOf = typeof(DefaultDynamicValueSerializer), Category = TestCategory.Unit)]
internal class WireFormat_Tests
{
    private const string FullExampleHex = "88A26964A469642D31A46E616D65A76578616D706C65A5636F756E7407A7656E61626C6564C3AD6F7074696F6E616C436F756E74C0A56974656D7391A36F6E65A6636F756E747381A36B657903A5696E6E657281A56C6162656CAB696E6E6572206C6162656C";
    private const string NullIdExampleHex = "88A26964D40000A46E616D65A76578616D706C65A5636F756E7400A7656E61626C6564C2AD6F7074696F6E616C436F756E74C0A56974656D73C0A6636F756E7473C0A5696E6E6572C0";
    private const string LargeNumbersExampleHex = "88A26964D9206161616161616161616161616161616161616161616161616161616161616161A46E616D65C0A5636F756E74CE00011170A7656E61626C6564C2AD6F7074696F6E616C436F756E74FFA56974656D73C0A6636F756E7473C0A5696E6E6572C0";
    private const string ReplaceObjectHex = "8CA26964A3616263A6726567696F6EA477657374A47461677391A174A47A6F6E6502A473697A65CD012CA86D6574616461746181A16DA16EA66C6162656C7381A16CA176A56E616D657392A178A179A76E6574776F726B82A46E616D65A36E6574A463696472AC3139322E302E322E302F3234A66F7061717565A16FA57A6F6E657391A17AAD777261707065645F7A6F6E657391A177";
    private const string EmptyReplaceObjectHex = "8CA26964D40000A6726567696F6EC0A474616773C0A47A6F6E65C0A473697A65C0A86D65746164617461C0A66C6162656C73C0A56E616D6573C0A76E6574776F726BC0A66F7061717565C0A57A6F6E6573C0AD777261707065645F7A6F6E6573C0";

    private const string ExampleId = "id-1";
    private const string ExampleName = "example";
    private const int ExampleCount = 7;
    private const string ListItem = "one";
    private const string MapKey = "key";
    private const int MapValue = 3;
    private const string InnerLabel = "inner label";
    private const int LongIdLength = 32;
    private const int LargeCount = 70000;
    private const int NegativeCount = -1;

    private const string ReplaceId = "abc";
    private const string ReplaceRegion = "west";
    private const string ReplaceTag = "t";
    private const int ReplaceZone = 2;
    private const int ReplaceSize = 300;
    private const string MetadataKey = "m";
    private const string MetadataValue = "n";
    private const string LabelKey = "l";
    private const string LabelValue = "v";
    private const string FirstName = "x";
    private const string SecondName = "y";
    private const string NetworkName = "net";
    private const string NetworkCidr = "192.0.2.0/24";
    private const string OpaqueText = "o";
    private const string ZoneName = "z";
    private const string WrappedZoneName = "w";

    private IDynamicValueSerializer _serializer;

    [SetUp]
    public void Setup()
    {
        _serializer = new DefaultDynamicValueSerializer(new MessagePackFormatterFactory[] { new WrappedValueFormatterFactory() });
    }

    private static SerializationExample FullExample() => new()
    {
        Id = ExampleId,
        Name = ExampleName,
        Count = ExampleCount,
        Enabled = true,
        OptionalCount = null,
        Items = new List<string> { ListItem },
        Counts = new Dictionary<string, int> { [MapKey] = MapValue },
        Inner = new SerializationInner { Label = InnerLabel },
    };

    private static ReplaceTestObject FullReplaceObject() => new()
    {
        Id = ReplaceId,
        Region = ReplaceRegion,
        Tags = new[] { ReplaceTag },
        Zone = ReplaceZone,
        Size = ReplaceSize,
        Metadata = new Dictionary<string, string> { [MetadataKey] = MetadataValue },
        Labels = new WrappedValue<Dictionary<string, string>>(new Dictionary<string, string> { [LabelKey] = LabelValue }),
        Names = new WrappedValue<string[]>(new[] { FirstName, SecondName }),
        Network = new WrappedValue<ReplaceNetwork>(new ReplaceNetwork { Name = NetworkName, Cidr = NetworkCidr }),
        Opaque = new OpaqueValue(OpaqueText),
        Zones = new HashSet<string> { ZoneName },
        WrappedZones = new WrappedValue<HashSet<string>>(new HashSet<string> { WrappedZoneName }),
    };

    [Test]
    public void SerializeMsgPack_ForAnObjectWithEveryKindOfValue_WritesTheSameBytesAsMessagePack2()
    {
        Assert.That(_serializer.SerializeMsgPack(FullExample()), Is.EqualTo(Convert.FromHexString(FullExampleHex)));
    }

    [Test]
    public void DeserializeMsgPack_ForTheBytesOfAnObjectWithEveryKindOfValue_ReadsEveryValue()
    {
        SerializationExample result = _serializer.DeserializeMsgPack<SerializationExample>(Convert.FromHexString(FullExampleHex));

        Assert.That(
            (result.Id, result.Name, result.Count, result.Enabled, result.OptionalCount, result.Items, result.Counts, result.Inner.Label),
            Is.EqualTo((ExampleId, ExampleName, ExampleCount, true, (int?)null, new List<string> { ListItem }, new Dictionary<string, int> { [MapKey] = MapValue }, InnerLabel)));
    }

    [Test]
    public void SerializeMsgPack_ForANullComputedValueAndNullMembers_WritesTheSameBytesAsMessagePack2()
    {
        Assert.That(_serializer.SerializeMsgPack(new SerializationExample { Id = null, Name = ExampleName }), Is.EqualTo(Convert.FromHexString(NullIdExampleHex)));
    }

    [Test]
    public void DeserializeMsgPack_ForTheBytesOfANullComputedValue_ReadsNull()
    {
        SerializationExample result = _serializer.DeserializeMsgPack<SerializationExample>(Convert.FromHexString(NullIdExampleHex));

        Assert.That((result.Id, result.Name, result.Items), Is.EqualTo(((string)null, ExampleName, (List<string>)null)));
    }

    [Test]
    public void SerializeMsgPack_ForALongStringAndLargeAndNegativeNumbers_WritesTheSameBytesAsMessagePack2()
    {
        SerializationExample example = new() { Id = new string('a', LongIdLength), Count = LargeCount, OptionalCount = NegativeCount };

        Assert.That(_serializer.SerializeMsgPack(example), Is.EqualTo(Convert.FromHexString(LargeNumbersExampleHex)));
    }

    [Test]
    public void DeserializeMsgPack_ForTheBytesOfALongStringAndLargeAndNegativeNumbers_ReadsTheValues()
    {
        SerializationExample result = _serializer.DeserializeMsgPack<SerializationExample>(Convert.FromHexString(LargeNumbersExampleHex));

        Assert.That((result.Id, result.Count, result.OptionalCount), Is.EqualTo((new string('a', LongIdLength), LargeCount, (int?)NegativeCount)));
    }

    [Test]
    public void SerializeMsgPack_ForAnObjectWithWrappedAndFormattedMembers_WritesTheSameBytesAsMessagePack2()
    {
        Assert.That(_serializer.SerializeMsgPack(FullReplaceObject()), Is.EqualTo(Convert.FromHexString(ReplaceObjectHex)));
    }

    [Test]
    public void DeserializeMsgPack_ForTheBytesOfAnObjectWithWrappedAndFormattedMembers_ReadsEveryValue()
    {
        ReplaceTestObject result = _serializer.DeserializeMsgPack<ReplaceTestObject>(Convert.FromHexString(ReplaceObjectHex));

        Assert.That(_serializer.SerializeMsgPack(result), Is.EqualTo(Convert.FromHexString(ReplaceObjectHex)));
        Assert.That(
            (result.Labels.Value.Value[LabelKey], result.Names.Value.Value, result.Network.Value.Value.Cidr, result.Opaque.Text, result.WrappedZones.Value.Value),
            Is.EqualTo((LabelValue, new[] { FirstName, SecondName }, NetworkCidr, OpaqueText, new HashSet<string> { WrappedZoneName })));
    }

    [Test]
    public void SerializeMsgPack_ForAnObjectWithoutValues_WritesTheSameBytesAsMessagePack2()
    {
        Assert.That(_serializer.SerializeMsgPack(new ReplaceTestObject()), Is.EqualTo(Convert.FromHexString(EmptyReplaceObjectHex)));
    }

    [Test]
    public void DeserializeMsgPack_ForTheBytesOfAnObjectWithoutValues_ReadsNullForEveryValue()
    {
        ReplaceTestObject result = _serializer.DeserializeMsgPack<ReplaceTestObject>(Convert.FromHexString(EmptyReplaceObjectHex));

        Assert.That(
            (result.Id, result.Region, result.Labels, result.Opaque, result.WrappedZones),
            Is.EqualTo(((string)null, (string)null, (WrappedValue<Dictionary<string, string>>?)null, (OpaqueValue)null, (WrappedValue<HashSet<string>>?)null)));
    }
}
