using System.Text.Json.Serialization;

namespace StudioWhy.Terraform.Plugin.Testing.Json;

public record PriorState
{
    [JsonPropertyName("format_version")]
    public string FormatVersion { get; init; }

    [JsonPropertyName("terraform_version")]
    public string TerraformVersion { get; init; }

    [JsonPropertyName("values")]
    public StateValues Values { get; init; }
}
