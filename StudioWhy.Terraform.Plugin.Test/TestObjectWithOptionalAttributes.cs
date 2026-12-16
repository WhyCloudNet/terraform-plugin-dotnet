using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test;

[MessagePackObject]
public class TestObjectWithOptionalAttributes
{
    [Key("required_string")]
    [Required]
    public string RequiredString { get; set; }

    [Key("nested_int")]
    public int? NestedInt { get; set; }
}
