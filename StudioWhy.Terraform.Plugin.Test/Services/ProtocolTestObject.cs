using System.ComponentModel;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// The one resource, data source and provider configuration type the protocol service tests register.
/// </summary>
[SchemaVersion(1)]
[MessagePackObject]
public class ProtocolTestObject
{
    [Key(ProtocolTestData.IdAttribute)]
    [Computed(typeof(ComputedStringValueFormatter))]
    [Description("Unique ID for this object.")]
    public string Id { get; set; }

    [Key(ProtocolTestData.NameAttribute)]
    [Description("Name of this object.")]
    [Required]
    public string Name { get; set; }
}
