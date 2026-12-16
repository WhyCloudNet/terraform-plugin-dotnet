using System.Collections.Generic;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

[SchemaVersion(1)]
[MessagePackObject]
internal class MapOfObjectsSchemaExample
{
    [Key("items")]
    [System.ComponentModel.Description("A map of objects.")]
    public Dictionary<string, TestObjectWithOptionalAttributes> Items { get; set; }
}
