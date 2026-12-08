using System.Collections.Generic;
using System.ComponentModel;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Test.ResourceProvider;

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

    [Key("triggers")]
    [RequiresReplace]
    [TerraformTypeOverride(typeof(Dictionary<string, string>), typeof(NullableWrappedValueFormatter<Dictionary<string, string>>))]
    [Description("An optional map inside a wrapper, like Variable<T>. Changing its contents replaces the resource.")]
    public WrappedValue<Dictionary<string, string>>? Triggers { get; set; }

    [Key("label")]
    [Computed(typeof(ComputedStringValueFormatter))]
    [Description("A label the provider computes from the name.")]
    public string Label { get; set; }
}
