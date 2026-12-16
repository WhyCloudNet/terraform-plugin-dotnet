using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test.Schemas.Types;

// Missing [MessagePackObject]
internal class TestMissingAttrObject
{
    [Key("some_attribute")]
    [Required]
    public string SomeAttribute { get; set; }
}
