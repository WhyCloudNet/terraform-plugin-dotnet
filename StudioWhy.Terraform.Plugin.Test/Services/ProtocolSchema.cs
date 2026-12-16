using System.Collections.Generic;

namespace StudioWhy.Terraform.Plugin.Test.Services;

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
