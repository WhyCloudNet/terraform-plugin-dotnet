using System.Text.Json.Serialization;

namespace StudioWhy.Terraform.Plugin.Testing.Json;

public class StateValues
{
    [JsonPropertyName("root_module")]
    public Module RootModule { get; init; }
}
