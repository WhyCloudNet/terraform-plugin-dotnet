using Google.Protobuf;
using StudioWhy.Terraform.Plugin.Test.Services;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// The two encodings a dynamic value can arrive in. Terraform sends MessagePack. Some callers send JSON. An empty one is neither.
/// </summary>
internal sealed record WirePayload(ByteString Msgpack, ByteString Json)
{
    public static WirePayload Empty => new WirePayload(ByteString.Empty, ByteString.Empty);

    public static WirePayload OfMsgpack(ProtocolTestObject value) => new WirePayload(ProtocolWire.Encode(value), ByteString.Empty);

    public static WirePayload OfJson(string json) => new WirePayload(ByteString.Empty, ByteString.CopyFromUtf8(json));
}
