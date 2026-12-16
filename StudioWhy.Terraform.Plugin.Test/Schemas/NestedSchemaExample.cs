using System.Collections.Generic;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

[SchemaVersion(1)]
[MessagePackObject]
internal class NestedSchemaExample
{
    [Key("single")]
    [System.ComponentModel.Description("One object.")]
    public TestObjectWithOptionalAttributes Single { get; set; }

    [Key("names")]
    [System.ComponentModel.Description("A list of strings.")]
    public List<string> Names { get; set; }

    [Key("overridden")]
    [System.ComponentModel.Description("Overridden to a string.")]
    [TerraformTypeOverride(typeof(ComputedStringValueFormatter), TerraformType = typeof(string))]
    public TestObjectNoOptionalAttributes Overridden { get; set; }
}
