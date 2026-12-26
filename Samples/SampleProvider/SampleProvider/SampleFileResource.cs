using System.ComponentModel;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace SampleProvider;

[SchemaVersion(1)]
[MessagePackObject]
public class SampleFileResource
{
    [Key("id")]
    [Computed(typeof(ComputedStringValueFormatter))]
    [Description("Unique ID for this resource.")]
    public string? Id { get; set; }

    [Key("path")]
    [Description("Path to the file.")]
    [Required]
    public string Path { get; set; } = string.Empty;

    [Key("content")]
    [Description("Contents of the file.")]
    [Required]
    public string Content { get; set; } = string.Empty;
}
