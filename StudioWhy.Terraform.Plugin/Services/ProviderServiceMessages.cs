namespace StudioWhy.Terraform.Plugin.Services;

/// <summary>
/// The texts of the diagnostics the tfplugin5 and tfplugin6 services create themselves.
/// </summary>
internal static class ProviderServiceMessages
{
    /// <summary>
    /// The summary of the error diagnostic that carries a provider exception message.
    /// </summary>
    public const string ProviderFailureSummary = "The provider failed.";

    /// <summary>
    /// The summary of the diagnostic for an RPC this plugin host does not implement.
    /// </summary>
    public const string UnsupportedRpcSummary = "Unsupported RPC.";

    /// <summary>
    /// Gets the detail of the diagnostic for an RPC this plugin host does not implement.
    /// </summary>
    /// <param name="rpc">The name of the RPC.</param>
    /// <returns>The detail text.</returns>
    public static string UnsupportedRpcDetail(string rpc) => $"The {rpc} RPC is not supported by this provider.";
}
