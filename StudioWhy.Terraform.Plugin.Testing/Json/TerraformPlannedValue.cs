using System.Text.Json.Serialization;

namespace StudioWhy.Terraform.Plugin.Testing.Json;

public record TerraformPlannedValue
{
    [JsonPropertyName("sensitive")]
    public bool Sensitive { get; init; }

    [JsonPropertyName("type")]
    public string Type { get; init; }

    [JsonPropertyName("value")]
    public string Value { get; init; }
}
