using System.Threading.Tasks;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// The provider RPCs both protocol versions share, with the version's own request and response messages hidden.
/// The tfplugin5 and tfplugin6 services run the same test cases through this interface.
/// </summary>
internal interface IProviderProtocol
{
    /// <summary>
    /// Gets or sets a value indicating whether the requests that can carry client capabilities carry the ones current Terraform sends,
    /// which allow deferrals and write-only attributes.
    /// </summary>
    bool SendsClientCapabilities { get; set; }

    Task<ProtocolSchema> GetProviderSchemaAsync();

    Task<ProtocolResponse> ValidateProviderConfigAsync(ProtocolTestObject config);

    Task<ProtocolResponse> ConfigureProviderAsync(ProtocolTestObject config);

    Task<ProtocolResponse> ValidateResourceConfigAsync(string typeName, ProtocolTestObject config);

    Task<ProtocolResponse> ValidateDataResourceConfigAsync(string typeName, ProtocolTestObject config);

    Task<ProtocolResponse> PlanResourceChangeAsync(string typeName, ProtocolTestObject prior, ProtocolTestObject proposed);

    Task<ProtocolResponse> ApplyResourceChangeAsync(string typeName, ProtocolTestObject prior, ProtocolTestObject planned);

    Task<ProtocolResponse> ReadResourceAsync(string typeName, ProtocolTestObject current);

    Task<ProtocolResponse> ImportResourceStateAsync(string typeName, string id);

    Task<ProtocolResponse> UpgradeResourceStateAsync(string typeName, long version, string rawStateJson);

    Task<ProtocolResponse> ReadDataSourceAsync(string typeName, ProtocolTestObject config);

    Task<ProtocolResponse> StopProviderAsync();

    Task<ProtocolServerCapabilities> GetMetadataServerCapabilitiesAsync();

    Task<ProtocolIdentitySchemas> GetResourceIdentitySchemasAsync();

    /// <summary>
    /// Calls an optional RPC this provider does not support, by name, with an empty request.
    /// </summary>
    Task CallUnsupportedRpcAsync(string rpc);
}
