using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test.Schemas.Types;

[MessagePackObject]
internal class TestObjectWithEveryOptionalKind
{
    [Key("name")]
    public string Name { get; set; }

    [Key("note")]
    public string Note { get; set; }

    [Key("count")]
    public int Count { get; set; }

    [Key("enabled")]
    [Required]
    public bool Enabled { get; set; }
}
