using System.Collections.Generic;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// What the tests look at in a GetResourceIdentitySchemas response: the resource types that have an identity schema, and the diagnostic details.
/// </summary>
internal sealed record ProtocolIdentitySchemas(IReadOnlyList<string> ResourceTypes, IReadOnlyList<string> Diagnostics);
