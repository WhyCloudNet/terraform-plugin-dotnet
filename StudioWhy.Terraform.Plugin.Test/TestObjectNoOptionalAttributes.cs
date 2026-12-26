using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test;

[MessagePackObject]
public class TestObjectNoOptionalAttributes
{
    [Key("required_string")]
    [Required]
    public string RequiredString { get; set; }
}
