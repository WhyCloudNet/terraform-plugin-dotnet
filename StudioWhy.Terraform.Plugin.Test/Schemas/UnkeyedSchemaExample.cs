using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

[SchemaVersion(1)]
[MessagePackObject]
internal class UnkeyedSchemaExample
{
    [System.ComponentModel.Description("Has no key.")]
    public string Unkeyed { get; set; }
}
