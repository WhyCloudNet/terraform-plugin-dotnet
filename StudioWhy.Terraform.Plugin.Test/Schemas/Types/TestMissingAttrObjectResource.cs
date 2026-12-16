using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test.Schemas.Types;

[SchemaVersion(1)]
[MessagePackObject]
internal class TestMissingAttrObjectResource
{
    [Key("object_attribute")]
    [Required]
    public TestMissingAttrObject ObjectAttribute { get; set; }
}
