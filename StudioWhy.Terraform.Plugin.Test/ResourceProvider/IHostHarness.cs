using System.Collections.Generic;
using System.Threading.Tasks;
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
