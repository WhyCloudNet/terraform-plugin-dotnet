using System;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

[SchemaVersion(4)]
[MessagePackObject]
internal class VersionedSchemaExample
{
    [Key("described")]
    [System.ComponentModel.Description("A described attribute.")]
    public string Described { get; set; }

    [Key("required_string")]
    [System.ComponentModel.Description("Required.")]
    [Required]
    public string RequiredString { get; set; }

    [Key("required_int")]
    [System.ComponentModel.Description("Required number.")]
    public int RequiredInt { get; set; }

    [Key("optional_int")]
    [System.ComponentModel.Description("Optional number.")]
    public int? OptionalInt { get; set; }

    [Key("computed_id")]
    [System.ComponentModel.Description("Computed by the provider.")]
    [Computed(typeof(ComputedStringValueFormatter))]
    public string ComputedId { get; set; }

    [Key("secret")]
    [System.ComponentModel.Description("A secret.")]
    [Sensitive]
    public string Secret { get; set; }

    [Key("old")]
    [System.ComponentModel.Description("No longer used.")]
    [Obsolete("Use described instead.")]
    public string Old { get; set; }

    [Key("ignored")]
    [System.ComponentModel.Description("Never in the schema.")]
    [IgnoreMember]
    public string Ignored { get; set; }
}
