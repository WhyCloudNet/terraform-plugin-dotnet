using System;
using MessagePack;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Serialization;

[TestFixture]
[Category(TestCategory.Unit)]
internal class ComputedStringValueFormatter_Tests
{
    private const byte UnknownExtensionTypeCode = 0;
    private const string ExampleText = "computed text";
    private const string UnicodeText = "\u00e9\u4e2d\u6587";

    private static readonly byte[] UnknownBytes = new byte[] { 0xd4, UnknownExtensionTypeCode, 0x00 };
    private static readonly byte[] NilBytes = new byte[] { 0xc0 };

    private ComputedStringValueFormatter _formatter;

    [SetUp]
    public void Setup()
    {
        _formatter = new ComputedStringValueFormatter();
    }

    private byte[] Write(string value)
    {
        System.Buffers.ArrayBufferWriter<byte> buffer = new();
        MessagePackWriter writer = new(buffer);
        _formatter.Serialize(ref writer, value, MessagePackSerializerOptions.Standard);
        writer.Flush();
        return buffer.WrittenSpan.ToArray();
    }

    private string Read(byte[] bytes)
    {
        MessagePackReader reader = new(bytes);
        return _formatter.Deserialize(ref reader, MessagePackSerializerOptions.Standard);
    }

    [TestCase(ExampleText)]
    [TestCase("")]
    [TestCase(UnicodeText)]
    public void Serialize_ThenDeserialize_RoundTripsAString(string text)
    {
        Assert.That(Read(Write(text)), Is.EqualTo(text));
    }

    [Test]
    public void Serialize_ForNull_WritesTheUnknownExtensionNotNil()
    {
        Assert.That(Write(null), Is.EqualTo(UnknownBytes));
    }

    [Test]
    public void Deserialize_ForTheUnknownExtension_ReturnsNull()
    {
        Assert.That(Read(UnknownBytes), Is.Null);
    }

    [Test]
    public void Deserialize_ForNil_ReturnsNull()
    {
        Assert.That(Read(NilBytes), Is.Null);
    }

    [Test]
    public void Serialize_ThenDeserialize_RoundTripsNullThroughTheUnknownExtension()
    {
        Assert.That(Read(Write(null)), Is.Null);
    }

    [Test]
    public void Deserialize_ForAnIntegerValue_Throws()
    {
        byte[] integer = MessagePackSerializer.Serialize(5);

        Assert.Throws<MessagePackSerializationException>(() => Read(integer));
    }

    [Test]
    public void Serialize_ForAString_WritesAMessagePackString()
    {
        byte[] bytes = Write(ExampleText);

        Assert.That(MessagePackSerializer.Deserialize<string>(bytes), Is.EqualTo(ExampleText));
    }
}
