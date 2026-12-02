using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using MessagePack;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Serialization;

[TestFixture]
[Category(TestCategory.Unit)]
internal class DefaultDynamicValueSerializer_Tests
{
    private const string ExampleName = "example";
    private const string ExampleId = "id-1";
    private const int ExampleCount = 7;
    private const string ListItem = "one";
    private const string MapKey = "key";
    private const int MapValue = 3;
    private const string InnerLabel = "inner label";

    private IDynamicValueSerializer _serializer;

    [SetUp]
    public void Setup()
    {
        _serializer = new DefaultDynamicValueSerializer();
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

    [Test]
    public void SerializeMsgPack_ThenDeserializeMsgPack_RoundTripsEveryKindOfValue()
    {
        byte[] bytes = _serializer.SerializeMsgPack(FullExample());

        SerializationExample result = _serializer.DeserializeMsgPack<SerializationExample>(bytes);

        Assert.That(result.Id, Is.EqualTo(ExampleId));
        Assert.That(result.Name, Is.EqualTo(ExampleName));
        Assert.That(result.Count, Is.EqualTo(ExampleCount));
        Assert.That(result.Enabled, Is.True);
        Assert.That(result.OptionalCount, Is.Null);
        Assert.That(result.Items, Is.EqualTo(new[] { ListItem }));
        Assert.That(result.Counts, Is.EqualTo(new Dictionary<string, int> { [MapKey] = MapValue }));
        Assert.That(result.Inner.Label, Is.EqualTo(InnerLabel));
    }

    [Test]
    public void SerializeMsgPack_ThenDeserializeMsgPack_KeepsEmptyCollectionsAndEmptyStringsApart_FromNull()
    {
        SerializationExample example = new() { Name = string.Empty, Items = new List<string>(), Counts = new Dictionary<string, int>(), Inner = new SerializationInner() };

        SerializationExample result = _serializer.DeserializeMsgPack<SerializationExample>(_serializer.SerializeMsgPack(example));

        Assert.That(result.Name, Is.EqualTo(string.Empty));
        Assert.That(result.Items, Is.Empty);
        Assert.That(result.Counts, Is.Empty);
        Assert.That(result.Inner.Label, Is.Null);
    }

    [Test]
    public void SerializeMsgPack_ThenDeserializeMsgPack_RoundTripsNullValues()
    {
        SerializationExample example = new() { Name = null, Items = null, Counts = null, Inner = null, OptionalCount = null };

        SerializationExample result = _serializer.DeserializeMsgPack<SerializationExample>(_serializer.SerializeMsgPack(example));

        Assert.That((result.Name, result.Items, result.Counts, result.Inner, result.OptionalCount), Is.EqualTo(((string)null, (List<string>)null, (Dictionary<string, int>)null, (SerializationInner)null, (int?)null)));
    }

    [Test]
    public void SerializeMsgPack_ForAComputedValueThatIsNull_WritesTheUnknownExtensionAndReadsItBackAsNull()
    {
        SerializationExample example = new() { Id = null, Name = ExampleName };

        byte[] bytes = _serializer.SerializeMsgPack(example);
        SerializationExample result = _serializer.DeserializeMsgPack<SerializationExample>(bytes);

        Assert.That(result.Id, Is.Null);
        Assert.That(result.Name, Is.EqualTo(ExampleName));
    }

    [Test]
    public void DeserializeMsgPack_ForAnUnknownComputedValue_ReturnsNullForThatValue()
    {
        MessagePackSerializerOptions options = MessagePackSerializerOptions.Standard.WithResolver(
            MessagePack.Resolvers.CompositeResolver.Create(new UnknownFormatter(), MessagePack.Resolvers.ContractlessStandardResolver.Instance));
        Dictionary<string, object> values = new()
        {
            ["id"] = new Unknown(),
            ["name"] = ExampleName,
        };
        byte[] bytes = MessagePackSerializer.Serialize(values, options);

        SerializationExample result = _serializer.DeserializeMsgPack<SerializationExample>(bytes);

        Assert.That(result.Id, Is.Null);
        Assert.That(result.Name, Is.EqualTo(ExampleName));
    }

    [Test]
    public void DeserializeMsgPack_ForBytesThatAreNotTheTargetType_Throws()
    {
        byte[] bytes = MessagePackSerializer.Serialize(ExampleName);

        Assert.Throws<MessagePackSerializationException>(() => _serializer.DeserializeMsgPack<SerializationExample>(bytes));
    }

    [Test]
    public void DeserializeJson_ForAnObject_MatchesPropertyNamesIgnoringCase()
    {
        byte[] json = Encoding.UTF8.GetBytes("""
            {
              "name": "example",
              "COUNT": 7,
              "Enabled": true,
              "items": ["one"],
              "counts": { "key": 3 },
              "inner": { "label": "inner label" }
            }
            """);

        SerializationExample result = _serializer.DeserializeJson<SerializationExample>(json);

        Assert.That(result.Name, Is.EqualTo(ExampleName));
        Assert.That(result.Count, Is.EqualTo(ExampleCount));
        Assert.That(result.Enabled, Is.True);
        Assert.That(result.Items, Is.EqualTo(new[] { ListItem }));
        Assert.That(result.Counts[MapKey], Is.EqualTo(MapValue));
        Assert.That(result.Inner.Label, Is.EqualTo(InnerLabel));
    }

    [Test]
    public void DeserializeJson_ForAnEmptyObject_ReturnsTheDefaults()
    {
        SerializationExample result = _serializer.DeserializeJson<SerializationExample>(Encoding.UTF8.GetBytes("{}"));

        Assert.That((result.Name, result.Count, result.OptionalCount, result.Items), Is.EqualTo(((string)null, 0, (int?)null, (List<string>)null)));
    }

    [Test]
    public void DeserializeJson_ForExplicitNullsAndEmptyCollections_KeepsThemApart()
    {
        byte[] json = Encoding.UTF8.GetBytes("""
            {
              "name": null,
              "optionalCount": null,
              "items": [],
              "counts": {}
            }
            """);

        SerializationExample result = _serializer.DeserializeJson<SerializationExample>(json);

        Assert.That(result.Name, Is.Null);
        Assert.That(result.OptionalCount, Is.Null);
        Assert.That(result.Items, Is.Empty);
        Assert.That(result.Counts, Is.Empty);
    }

    [Test]
    public void DeserializeJson_ForTheJsonNullLiteral_ThrowsInvalidOperation()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => _serializer.DeserializeJson<SerializationExample>(Encoding.UTF8.GetBytes("null")));

        Assert.That(exception.Message, Is.EqualTo("Invalid Json provided"));
    }

    [Test]
    public void DeserializeJson_ForTextThatIsNotJson_Throws()
    {
        Assert.Throws<JsonException>(() => _serializer.DeserializeJson<SerializationExample>(Encoding.UTF8.GetBytes("not json")));
    }
}

[MessagePackObject]
public class SerializationExample
{
    [Key("id")]
    [Computed(typeof(ComputedStringValueFormatter))]
    public string Id { get; set; }

    [Key("name")]
    public string Name { get; set; }

    [Key("count")]
    public int Count { get; set; }

    [Key("enabled")]
    public bool Enabled { get; set; }

    [Key("optionalCount")]
    public int? OptionalCount { get; set; }

    [Key("items")]
    public List<string> Items { get; set; }

    [Key("counts")]
    public Dictionary<string, int> Counts { get; set; }

    [Key("inner")]
    public SerializationInner Inner { get; set; }
}

[MessagePackObject]
public class SerializationInner
{
    [Key("label")]
    public string Label { get; set; }
}

/// <summary>
/// A placeholder for the msgpack extension type 0 that Terraform sends for an unknown value.
/// </summary>
internal sealed class Unknown
{
}

internal sealed class UnknownFormatter : MessagePack.Formatters.IMessagePackFormatter<Unknown>, MessagePack.IFormatterResolver
{
    public Unknown Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
    {
        throw new NotSupportedException();
    }

    public void Serialize(ref MessagePackWriter writer, Unknown value, MessagePackSerializerOptions options)
    {
        writer.WriteExtensionFormat(new ExtensionResult(0, new byte[1]));
    }

    public MessagePack.Formatters.IMessagePackFormatter<T> GetFormatter<T>()
    {
        return typeof(T) == typeof(Unknown) ? (MessagePack.Formatters.IMessagePackFormatter<T>)(object)this : null;
    }
}
