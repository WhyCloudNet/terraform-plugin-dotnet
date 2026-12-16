using System;
using MessagePack;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

[TestFixture(TestOf = typeof(WireValueComparer), Category = TestCategory.Unit)]
internal class WireValueComparer_Tests
{
    private const string NoFormatterMessageStart = "Type 'StudioWhy.Terraform.Plugin.Test.ResourceProvider.OpaqueValue' is not found in ";
    private const string BrokenFormatterMessage = "The formatter is broken.";
    private const string SameText = "same";
    private const string OtherText = "other";

    [Test]
    public void SerializeMsgPack_ForATypeNoFormatterServes_ThrowsInvalidOperationExceptionThatNamesTheType()
    {
        IDynamicValueSerializer serializer = new DefaultDynamicValueSerializer();

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => serializer.SerializeMsgPack(new OpaqueValue(SameText)));

        Assert.That(exception.Message, Does.StartWith(NoFormatterMessageStart));
    }

    [Test]
    public void AreEqual_WhenNoFormatterServesTheType_ComparesWithEquals()
    {
        WireValueComparer comparer = new(new DefaultDynamicValueSerializer());

        Assert.That(comparer.AreEqual(typeof(OpaqueValue), null, new OpaqueValue(SameText), new OpaqueValue(SameText)), Is.True);
        Assert.That(comparer.AreEqual(typeof(OpaqueValue), null, new OpaqueValue(SameText), new OpaqueValue(OtherText)), Is.False);
    }

    [Test]
    public void AreEqual_WhenTheSerializerThrowsASerializationException_ComparesWithEquals()
    {
        WireValueComparer comparer = new(new ThrowingSerializer(new MessagePackSerializationException(BrokenFormatterMessage)));

        Assert.That(comparer.AreEqual(typeof(OpaqueValue), null, new OpaqueValue(SameText), new OpaqueValue(SameText)), Is.True);
        Assert.That(comparer.AreEqual(typeof(OpaqueValue), null, new OpaqueValue(SameText), new OpaqueValue(OtherText)), Is.False);
    }

    [Test]
    public void AreEqual_WhenAFormatterThrowsAnotherInvalidOperationException_Propagates()
    {
        WireValueComparer comparer = new(new ThrowingSerializer(new InvalidOperationException(BrokenFormatterMessage)));

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => comparer.AreEqual(typeof(OpaqueValue), null, new OpaqueValue(SameText), new OpaqueValue(SameText)));

        Assert.That(exception.Message, Is.EqualTo(BrokenFormatterMessage));
    }

    [Test]
    public void AreEqual_WhenAFormatterThrowsAnotherInvalidOperationException_DoesNotRememberTheTypeAsWithoutAWireForm()
    {
        ThrowingSerializer serializer = new(new InvalidOperationException(BrokenFormatterMessage));
        WireValueComparer comparer = new(serializer);

        InvalidOperationException firstException = Assert.Throws<InvalidOperationException>(() => comparer.AreEqual(typeof(OpaqueValue), null, new OpaqueValue(SameText), new OpaqueValue(SameText)));
        InvalidOperationException secondException = Assert.Throws<InvalidOperationException>(() => comparer.AreEqual(typeof(OpaqueValue), null, new OpaqueValue(SameText), new OpaqueValue(SameText)));

        Assert.That(firstException.Message, Is.EqualTo(BrokenFormatterMessage));
        Assert.That(secondException.Message, Is.EqualTo(BrokenFormatterMessage));

        Assert.That(serializer.Calls, Is.EqualTo(2));
    }

    private sealed class ThrowingSerializer : IDynamicValueSerializer
    {
        private readonly Exception _exception;

        public ThrowingSerializer(Exception exception)
        {
            _exception = exception;
        }

        public int Calls { get; private set; }

        public T DeserializeJson<T>(ReadOnlyMemory<byte> value)
        {
            throw new NotSupportedException();
        }

        public T DeserializeMsgPack<T>(ReadOnlyMemory<byte> value)
        {
            throw new NotSupportedException();
        }

        public byte[] SerializeMsgPack<T>(T value)
        {
            Calls++;
            throw _exception;
        }
    }
}
