using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StudioWhy.Terraform.Plugin.Testing.Json;

// See https://www.terraform.io/internals/json-format#change-representation
public record TerraformJsonChange
{
    [JsonPropertyName("actions")]
    public ImmutableList<string> Actions { get; init; }

    [JsonPropertyName("before")]
    public JsonElement Before { get; init; }

    [JsonPropertyName("after")]
    public JsonElement After { get; init; }
}
