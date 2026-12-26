using System.Text.Json;
using System.Text.Json.Serialization;

namespace StudioWhy.Terraform.Plugin.Testing.Json;

public class Resource
{
    [JsonPropertyName("address")]
    public string Address { get; init; }

    [JsonPropertyName("mode")]
    public string Mode { get; init; }

    [JsonPropertyName("type")]
    public string Type { get; init; }

    [JsonPropertyName("name")]
    public string Name { get; init; }

    [JsonPropertyName("provider_name")]
    public string ProviderName { get; init; }

    [JsonPropertyName("schema_version")]
    public int SchemaVersion { get; init; }

    [JsonPropertyName("values")]
    public JsonElement Values { get; init; }

    [JsonPropertyName("sensitive_values")]
    public JsonElement SensitiveValues { get; init; }
}
