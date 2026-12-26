using System.Collections.Generic;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

[SchemaVersion(1)]
[MessagePackObject]
internal class ListOfObjectsSchemaExample
{
    [Key("items")]
    [System.ComponentModel.Description("A list of objects.")]
    public List<TestObjectWithOptionalAttributes> Items { get; set; }
}
