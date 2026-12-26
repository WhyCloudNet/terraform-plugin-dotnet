using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace StudioWhy.Terraform.Plugin.Testing.Json;

// See https://www.terraform.io/internals/json-format#plan-representation
public record TerraformJsonPlan
{
    [JsonPropertyName("format_version")]
    public string FormatVersion { get; init; }

    [JsonPropertyName("terraform_version")]
    public string TerraformVersion { get; init; }

    [JsonPropertyName("planned_values")]
    public TerraformPlannedValues PlannedValues { get; init; }

    [JsonPropertyName("output_changes")]
    public Dictionary<string, TerraformJsonChange> OutputChanges { get; init; }

    [JsonPropertyName("resource_changes")]
    public ImmutableList<TerraformJsonResourceChange> ResourceChanges { get; init; }

    [JsonPropertyName("prior_state")]
    public PriorState PriorState { get; init; }
}
