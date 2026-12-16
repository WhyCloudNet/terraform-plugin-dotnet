namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// One warning-severity diagnostic of a response.
/// </summary>
internal sealed record ProtocolWarning(string Summary, string Detail);
