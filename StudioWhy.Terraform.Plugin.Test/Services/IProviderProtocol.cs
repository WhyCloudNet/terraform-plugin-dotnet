using System;
using System.Collections.Generic;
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

/// <summary>
/// What the tests look at in a response: the diagnostic details, the details of those that have error severity, and the states, decoded.
/// </summary>
internal sealed record ProtocolResponse(IReadOnlyList<string> Diagnostics, IReadOnlyList<string> ErrorDiagnostics, IReadOnlyList<ProtocolTestObject> States)
{
    /// <summary>
    /// Gets the diagnostics that have warning severity, as a summary and a detail.
    /// </summary>
    public IReadOnlyList<ProtocolWarning> Warnings { get; init; } = Array.Empty<ProtocolWarning>();

    /// <summary>
    /// Gets a value indicating whether the response defers the change.
    /// </summary>
    public bool Deferred { get; init; }
}

/// <summary>
/// One warning-severity diagnostic of a response.
/// </summary>
internal sealed record ProtocolWarning(string Summary, string Detail);

/// <summary>
/// What the tests look at in a provider schema: the names of the attributes and of each registered type.
/// </summary>
internal sealed record ProtocolSchema(
    IReadOnlyList<string> ProviderAttributes,
    IReadOnlyList<string> ResourceTypes,
    IReadOnlyList<string> DataSourceTypes)
{
    /// <summary>
    /// Gets the server capabilities of the response, or null when it has none.
    /// </summary>
    public ProtocolServerCapabilities ServerCapabilities { get; init; }
}
