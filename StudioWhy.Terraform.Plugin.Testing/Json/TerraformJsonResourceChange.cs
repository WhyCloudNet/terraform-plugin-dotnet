using System.Text.Json.Serialization;

namespace StudioWhy.Terraform.Plugin.Testing.Json;

public record TerraformJsonResourceChange
{
    [JsonPropertyName("address")]
    public string Address { get; init; }

    [JsonPropertyName("previous_address")]
    public string PreviousAddress { get; init; }

    [JsonPropertyName("module_address")]
    public string ModuleAddress { get; init; }

    [JsonPropertyName("mode")]
    public string Mode { get; init; }

    [JsonPropertyName("type")]
    public string Type { get; init; }

    [JsonPropertyName("name")]
    public string Name { get; init; }

    [JsonPropertyName("index")]
    public int Index { get; init; }

    [JsonPropertyName("deposed")]
    public string Deposed { get; init; }

    [JsonPropertyName("change")]
    public TerraformJsonChange Change { get; init; }

    [JsonPropertyName("action_reason")]
    public string ActionReason { get; init; }
}
