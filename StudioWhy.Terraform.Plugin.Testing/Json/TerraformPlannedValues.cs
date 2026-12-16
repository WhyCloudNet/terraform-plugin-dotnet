using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace StudioWhy.Terraform.Plugin.Testing.Json;

public record TerraformPlannedValues
{
    [JsonPropertyName("outputs")]
    public Dictionary<string, TerraformPlannedValue> Outputs { get; init; }
}
