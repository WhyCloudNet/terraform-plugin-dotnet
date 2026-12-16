using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test.Schemas.Types;

// The attribute comes from the base type, so the MessagePack source generator does not follow the member whose type has none.
[SchemaVersion(1)]
internal class TestMissingAttrObjectResource : InheritedMessagePackObject
{
    [Key("object_attribute")]
    [Required]
    public TestMissingAttrObject ObjectAttribute { get; set; }
}
