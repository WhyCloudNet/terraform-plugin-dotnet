using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

[SchemaVersion(1)]
internal class UnkeyedSchemaExample : InheritedMessagePackObject
{
    [System.ComponentModel.Description("Has no key.")]
    public string Unkeyed { get; set; }
}
