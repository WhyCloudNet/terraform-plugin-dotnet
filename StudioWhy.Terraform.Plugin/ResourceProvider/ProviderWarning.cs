namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// A warning a provider reports while it creates, updates, reads or deletes a resource.
/// Terraform shows it to the user and the operation still succeeds.
/// </summary>
/// <param name="Summary">The short text Terraform shows as the warning title. It must not be empty.</param>
/// <param name="Detail">The longer explanation, or null for none.</param>
public sealed record ProviderWarning(string Summary, string? Detail = null);
