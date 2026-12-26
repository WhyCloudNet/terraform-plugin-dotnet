namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// How a provider reports a warning. Call <see cref="Add"/> from <see cref="IResourceProvider{T}.CreateAsync"/>,
/// <see cref="IResourceProvider{T}.UpdateAsync"/>, <see cref="IResourceProvider{T}.ReadAsync"/> or
/// <see cref="IResourceProvider{T}.DeleteAsync"/>, on any thread the call continues on. The host adds every warning
/// reported during a call to the response as a warning diagnostic, and the operation still succeeds.
/// To fail the operation, throw a <see cref="TerraformResourceProviderException"/> instead.
/// </summary>
public static class ProviderWarnings
{
    /// <summary>
    /// Reports a warning for the call that is running. Outside a call, for example when a test runs a provider
    /// directly, the warning is dropped unless the caller opened a scope with <see cref="BeginScope"/>.
    /// </summary>
    /// <param name="summary">The short text Terraform shows as the warning title. It must not be empty.</param>
    /// <param name="detail">The longer explanation, or null for none.</param>
    public static void Add(string summary, string? detail = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(summary);
        ProviderWarningScope.Report(new ProviderWarning(summary, detail));
    }

    /// <summary>
    /// Starts collecting the warnings reported by the code that runs next, including its asynchronous continuations.
    /// The host does this around every call it makes to a provider, and a test can do it to read what a provider reported.
    /// </summary>
    /// <returns>The scope. Dispose it to stop collecting.</returns>
    public static ProviderWarningScope BeginScope()
    {
        return ProviderWarningScope.Begin();
    }
}
