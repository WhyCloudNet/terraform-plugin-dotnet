using System.ComponentModel;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

/// <summary>
/// A data source that looks a <see cref="LifecycleResource"/> up by its id.
/// </summary>
[SchemaVersion(1)]
[MessagePackObject]
public class LifecycleDataSource
{
    [Key("id")]
    [Description("The id of the resource to look up.")]
    [Required]
    [MessagePackFormatter(typeof(ComputedStringValueFormatter))]
    public string Id { get; set; }

    [Key("name")]
    [Description("The name of the resource that was found.")]
    [MessagePackFormatter(typeof(ComputedStringValueFormatter))]
    public string Name { get; set; }
}
