using Google.Protobuf;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// Encodes and decodes the MessagePack state Terraform sends, the same for both protocol versions.
/// A missing object is MessagePack nil, as Terraform sends for the prior state of a create.
/// </summary>
internal static class ProtocolWire
{
    private static readonly IDynamicValueSerializer Serializer = new DefaultDynamicValueSerializer();

    public static ByteString Encode(ProtocolTestObject value)
    {
        return ByteString.CopyFrom(Serializer.SerializeMsgPack(value));
    }

    public static ProtocolTestObject Decode(ByteString value)
    {
        return Serializer.DeserializeMsgPack<ProtocolTestObject>(value.Memory);
    }
}
