using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

[SchemaVersion(1)]
[MessagePackObject]
internal class UndescribedSchemaExample
{
    [Key("plain")]
    public string Plain { get; set; }
}
