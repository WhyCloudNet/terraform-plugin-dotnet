using System.Collections.Generic;
using System.Threading.Tasks;
using Google.Protobuf;
using StudioWhy.Terraform.Plugin.Test.Services;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// Calls the tfplugin5 and tfplugin6 host classes directly, with the version's own request and response messages hidden.
/// The host tests run every test case through this interface, once per protocol version.
/// </summary>
internal interface IHostHarness
{
    FakeProviderBackend Backend { get; }

    Task<ProtocolTestObject> ReadResourceAsync(WirePayload current);

    Task<ProtocolTestObject> ApplyResourceChangeAsync(WirePayload prior, WirePayload planned);

    Task<IReadOnlyList<ImportedState>> ImportResourceStateAsync(string typeName, string id);

    Task<ProtocolTestObject> ReadDataSourceAsync(WirePayload config);

    Task ConfigureProviderAsync(WirePayload config);
}

/// <summary>
/// One resource of an import response: the type name and the decoded state.
/// </summary>
internal sealed record ImportedState(string TypeName, ProtocolTestObject State);

/// <summary>
/// The two encodings a dynamic value can arrive in. Terraform sends MessagePack. Some callers send JSON. An empty one is neither.
/// </summary>
internal sealed record WirePayload(ByteString Msgpack, ByteString Json)
{
    public static WirePayload Empty => new WirePayload(ByteString.Empty, ByteString.Empty);

    public static WirePayload OfMsgpack(ProtocolTestObject value) => new WirePayload(ProtocolWire.Encode(value), ByteString.Empty);

    public static WirePayload OfJson(string json) => new WirePayload(ByteString.Empty, ByteString.CopyFromUtf8(json));
}
