using System;
using MessagePack;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

[TestFixture(TestOf = typeof(UnknownValueRemover), Category = TestCategory.Unit)]
internal class UnknownValueRemover_Tests
{
    private const sbyte UnknownTypeCode = 0;
    private const sbyte OtherTypeCode = 5;
    private const string FirstKey = "id";
    private const string SecondKey = "tags";
    private const string ThirdKey = "nested";
    private const string Text = "value";
    private const int Number = 7;
    private const byte PayloadByte = 0xc1;
    private const int LongPayloadLength = 9;

    private delegate void WriteState(ref MessagePackWriter writer);

    [Test]
    public void ReplaceWithNull_WithAnUnknownValue_WritesNullInItsPlace()
    {
        byte[] state = Write((ref MessagePackWriter writer) =>
        {
            writer.WriteMapHeader(2);
            writer.WriteString(FirstKey);
            WriteUnknown(ref writer);
            writer.WriteString(SecondKey);
            writer.WriteString(Text);
        });

        byte[] result = UnknownValueRemover.ReplaceWithNull(state);

        Assert.That(result, Is.EqualTo(Write((ref MessagePackWriter writer) =>
        {
            writer.WriteMapHeader(2);
            writer.WriteString(FirstKey);
            writer.WriteNil();
            writer.WriteString(SecondKey);
            writer.WriteString(Text);
        })));
    }

    [Test]
    public void ReplaceWithNull_WithUnknownValuesInsideListsMapsAndNestedObjects_WritesNullForEachOfThem()
    {
        byte[] state = Write((ref MessagePackWriter writer) =>
        {
            writer.WriteMapHeader(2);
            writer.WriteString(SecondKey);
            writer.WriteArrayHeader(3);
            writer.WriteString(Text);
            WriteUnknown(ref writer);
            writer.WriteInt32(Number);
            writer.WriteString(ThirdKey);
            writer.WriteMapHeader(1);
            writer.WriteString(FirstKey);
            WriteUnknown(ref writer);
        });

        byte[] result = UnknownValueRemover.ReplaceWithNull(state);

        Assert.That(UnknownValueRemover.ContainsUnknown(result), Is.False);
        Assert.That(result, Is.EqualTo(Write((ref MessagePackWriter writer) =>
        {
            writer.WriteMapHeader(2);
            writer.WriteString(SecondKey);
            writer.WriteArrayHeader(3);
            writer.WriteString(Text);
            writer.WriteNil();
            writer.WriteInt32(Number);
            writer.WriteString(ThirdKey);
            writer.WriteMapHeader(1);
            writer.WriteString(FirstKey);
            writer.WriteNil();
        })));
    }

    [Test]
    public void ReplaceWithNull_WithAnExtensionThatIsNotUnknown_KeepsIt()
    {
        byte[] state = Write((ref MessagePackWriter writer) =>
        {
            writer.WriteArrayHeader(1);
            WriteExtension(ref writer, OtherTypeCode, new byte[] { 1, 2 });
        });

        byte[] result = UnknownValueRemover.ReplaceWithNull(state);

        Assert.That(result, Is.EqualTo(state));
    }

    [Test]
    public void ReplaceWithNull_WithoutUnknownValues_ReturnsTheSameBytes()
    {
        byte[] state = Write((ref MessagePackWriter writer) =>
        {
            writer.WriteMapHeader(1);
            writer.WriteString(FirstKey);
            writer.WriteString(Text);
        });

        byte[] result = UnknownValueRemover.ReplaceWithNull(state);

        Assert.That(result, Is.SameAs(state));
    }

    [Test]
    public void ContainsUnknown_WithALongerOtherExtensionBeforeAnUnknownValue_ReturnsTrue()
    {
        byte[] state = WriteLongerExtensionThenUnknown();

        Assert.That(UnknownValueRemover.ContainsUnknown(state), Is.True);
    }

    [Test]
    public void ContainsUnknown_WithOnlyALongerOtherExtension_ReturnsFalse()
    {
        byte[] state = Write((ref MessagePackWriter writer) =>
        {
            writer.WriteArrayHeader(2);
            WriteExtension(ref writer, OtherTypeCode, LongPayload());
            writer.WriteString(Text);
        });

        Assert.That(UnknownValueRemover.ContainsUnknown(state), Is.False);
    }

    [Test]
    public void ReplaceWithNull_WithALongerOtherExtensionBeforeAnUnknownValue_KeepsTheExtensionAndWritesNullForTheUnknown()
    {
        byte[] state = WriteLongerExtensionThenUnknown();

        byte[] result = UnknownValueRemover.ReplaceWithNull(state);

        Assert.That(result, Is.EqualTo(Write((ref MessagePackWriter writer) =>
        {
            writer.WriteMapHeader(2);
            writer.WriteString(FirstKey);
            WriteExtension(ref writer, OtherTypeCode, LongPayload());
            writer.WriteString(SecondKey);
            writer.WriteNil();
        })));
    }

    [Test]
    public void ContainsUnknown_WithAnUnknownValueInsideAList_ReturnsTrue()
    {
        byte[] state = Write((ref MessagePackWriter writer) =>
        {
            writer.WriteArrayHeader(1);
            WriteUnknown(ref writer);
        });

        Assert.That(UnknownValueRemover.ContainsUnknown(state), Is.True);
    }

    // The payload bytes are not valid MessagePack values on their own (0xc1 is never used), so reading them as values fails.
    private static byte[] LongPayload()
    {
        byte[] payload = new byte[LongPayloadLength];
        Array.Fill(payload, PayloadByte);
        return payload;
    }

    private static byte[] WriteLongerExtensionThenUnknown()
    {
        return Write((ref MessagePackWriter writer) =>
        {
            writer.WriteMapHeader(2);
            writer.WriteString(FirstKey);
            WriteExtension(ref writer, OtherTypeCode, LongPayload());
            writer.WriteString(SecondKey);
            WriteUnknown(ref writer);
        });
    }

    private static void WriteUnknown(ref MessagePackWriter writer)
    {
        WriteExtension(ref writer, UnknownTypeCode, new byte[1]);
    }

    private static byte[] Write(WriteState write)
    {
        MessagePackWriter writer = default;
        try
        {
            write(ref writer);
            return writer.ToArray();
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static void WriteExtension(ref MessagePackWriter writer, sbyte typeCode, byte[] payload)
    {
        writer.WriteExtHeader(typeCode, payload.Length);
        writer.WriteRaw(payload);
    }
}
