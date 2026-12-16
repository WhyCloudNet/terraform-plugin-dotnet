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
    private const string ExampleText = "computed text";
    private const string UnicodeText = "\u00e9\u4e2d\u6587";

    // The expected bytes are what MessagePack 2.5.307 wrote, so the move to MessagePack 4 keeps the wire format.
    private const string UnknownHex = "D40000";
    private const string NilHex = "C0";
    private const string ExampleTextHex = "AD636F6D70757465642074657874";
    private const string EmptyTextHex = "A0";
    private const string UnicodeTextHex = "A8C3A9E4B8ADE69687";
    private const string LongTextHex = "D9206161616161616161616161616161616161616161616161616161616161616161";
    private const string LongerUnknownHex = "C702000102";
    private const string OtherExtensionHex = "D40500";
    private const string TruncatedUnknownHex = "C7050001";
    private const int LongTextLength = 32;

    private const string HolderHeaderHex = "91";

    // The value inside a one-element array, as ComputedStringHolder writes it.
    private static byte[] Write(string value)
    {
        byte[] bytes = MessagePackSerializer.Serialize(new ComputedStringHolder { Value = value });
        Assert.That(bytes[0], Is.EqualTo(Convert.FromHexString(HolderHeaderHex)[0]));
        return bytes[1..];
    }

    private static string Read(byte[] value)
    {
        return MessagePackSerializer.Deserialize<ComputedStringHolder>([.. Convert.FromHexString(HolderHeaderHex), .. value]).Value;
    }

    [TestCase(ExampleText)]
    [TestCase("")]
    [TestCase(UnicodeText)]
    public void Serialize_ThenDeserialize_RoundTripsAString(string text)
    {
        Assert.That(Read(Write(text)), Is.EqualTo(text));
    }

    [TestCase(ExampleText, ExampleTextHex)]
    [TestCase("", EmptyTextHex)]
    [TestCase(UnicodeText, UnicodeTextHex)]
    public void Serialize_ForAString_WritesTheSameBytesAsMessagePack2(string text, string expectedHex)
    {
        Assert.That(Write(text), Is.EqualTo(Convert.FromHexString(expectedHex)));
    }

    [Test]
    public void Serialize_ForAStringOf32Characters_WritesAStr8Header()
    {
        Assert.That(Write(new string('a', LongTextLength)), Is.EqualTo(Convert.FromHexString(LongTextHex)));
    }

    [Test]
    public void Serialize_ForNull_WritesTheUnknownExtensionNotNil()
    {
        Assert.That(Write(null), Is.EqualTo(Convert.FromHexString(UnknownHex)));
    }

    [Test]
    public void Deserialize_ForTheUnknownExtension_ReturnsNull()
    {
        Assert.That(Read(Convert.FromHexString(UnknownHex)), Is.Null);
    }

    [Test]
    public void Deserialize_ForAnUnknownExtensionWithALongerPayload_ReturnsNull()
    {
        Assert.That(Read(Convert.FromHexString(LongerUnknownHex)), Is.Null);
    }

    [Test]
    public void Deserialize_ForAnUnknownExtensionLongerThanTheDataThatIsLeft_Throws()
    {
        Assert.Throws<MessagePackSerializationException>(() => Read(Convert.FromHexString(TruncatedUnknownHex)));
    }

    [Test]
    public void Deserialize_ForNil_ReturnsNull()
    {
        Assert.That(Read(Convert.FromHexString(NilHex)), Is.Null);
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
    public void Deserialize_ForAnotherExtensionType_Throws()
    {
        Assert.Throws<MessagePackSerializationException>(() => Read(Convert.FromHexString(OtherExtensionHex)));
    }

    [Test]
    public void Serialize_ForAString_WritesAMessagePackString()
    {
        byte[] bytes = Write(ExampleText);

        Assert.That(MessagePackSerializer.Deserialize<string>(bytes), Is.EqualTo(ExampleText));
    }
}
