using System.Collections.Generic;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

[SchemaVersion(1)]
[MessagePackObject]
internal class SetOfObjectsSchemaExample
{
    [Key("items")]
    [System.ComponentModel.Description("A set of objects.")]
    public HashSet<TestObjectWithOptionalAttributes> Items { get; set; }
}
