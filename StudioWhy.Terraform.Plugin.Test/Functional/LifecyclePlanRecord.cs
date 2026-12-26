using StudioWhy.Terraform.Plugin.ResourceProvider;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

/// <summary>
/// What the lifecycle test provider saw in one plan: the prior and proposed labels, and the label of the configuration.
/// </summary>
/// <param name="Name">The name of the planned resource, which tells the plans of two resources apart.</param>
/// <param name="PriorLabel">The label in the prior state, or null.</param>
/// <param name="ProposedLabel">The label in the proposed state.</param>
/// <param name="ConfigLabel">The label in the configuration, which is null when it is unset or unknown.</param>
/// <param name="ConfigLabelState">Whether the configuration leaves the label null, sets it, or sets it to an unknown value.</param>
public sealed record LifecyclePlanRecord(string Name, string PriorLabel, string ProposedLabel, string ConfigLabel, ConfigValueState ConfigLabelState);
