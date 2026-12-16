using System;
using System.Collections.Generic;

namespace StudioWhy.Terraform.Plugin.Test.Services;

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
