using System.ComponentModel;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

/// <summary>
/// The resource of the lifecycle test provider. It has a computed id, a computed label derived from the name,
/// and a sensitive secret.
/// </summary>
[SchemaVersion(1)]
[MessagePackObject]
public class LifecycleResource
{
    [Key("id")]
    [Computed(typeof(ComputedStringValueFormatter))]
    [Description("Unique ID for this resource.")]
    public string Id { get; set; }

    [Key("name")]
    [Description("The name of the resource.")]
    [Required]
    public string Name { get; set; }

    [Key("size")]
    [Description("An optional size.")]
    public int? Size { get; set; }

    [Key("secret")]
    [Description("A secret that Terraform must not show.")]
    [Sensitive]
    public string Secret { get; set; }

    [Key("region")]
    [RequiresReplace]
    [Description("An optional region. Changing it cannot be done in place, so Terraform replaces the resource.")]
    public string Region { get; set; }

    [Key("label")]
    [Computed(typeof(ComputedStringValueFormatter))]
    [Description("A label the provider computes from the name.")]
    public string Label { get; set; }
}
