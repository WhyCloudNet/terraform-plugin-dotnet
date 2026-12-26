using StudioWhy.Terraform.Plugin.Test.Services;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// One resource of an import response: the type name and the decoded state.
/// </summary>
internal sealed record ImportedState(string TypeName, ProtocolTestObject State);
