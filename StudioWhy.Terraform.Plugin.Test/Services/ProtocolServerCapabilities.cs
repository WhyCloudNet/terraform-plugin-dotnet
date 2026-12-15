namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// The server capabilities of a GetProviderSchema or GetMetadata response.
/// </summary>
internal sealed record ProtocolServerCapabilities(bool PlanDestroy, bool GetProviderSchemaOptional, bool MoveResourceState, bool GenerateResourceConfig);
