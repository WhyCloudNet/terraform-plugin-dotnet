using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace StudioWhy.Terraform.Plugin.Testing.Json;

public class Module
{
    [JsonPropertyName("resources")]
    public ImmutableList<Resource> Resources { get; init; }
}
