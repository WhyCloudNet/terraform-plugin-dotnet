using System.Collections.Generic;
using System.ComponentModel;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// A resource type with attributes that require a replace and attributes that do not, for the RequiresReplace tests.
/// </summary>
[SchemaVersion(1)]
[MessagePackObject]
public class ReplaceTestObject
{
    public const string IdKey = "id";
    public const string RegionKey = "region";
    public const string TagsKey = "tags";
    public const string ZoneKey = "zone";
    public const string SizeKey = "size";
    public const string IgnoredKey = "ignored";
    public const string MetadataKey = "metadata";
    public const string LabelsKey = "labels";
    public const string NamesKey = "names";
    public const string NetworkKey = "network";
    public const string OpaqueKey = "opaque";
    public const string ZonesKey = "zones";
    public const string WrappedZonesKey = "wrapped_zones";

    [Key(IdKey)]
    [Computed(typeof(ComputedStringValueFormatter))]
    [Description("Unique ID for this object.")]
    public string Id { get; set; }

    [Key(RegionKey)]
    [RequiresReplace]
    [Description("Changing the region replaces the object.")]
    public string Region { get; set; }

    [Key(TagsKey)]
    [RequiresReplace]
    [Description("Changing the tags replaces the object.")]
    public string[] Tags { get; set; }

    [Key(ZoneKey)]
    [RequiresReplace]
    [Description("Changing the zone replaces the object.")]
    public int? Zone { get; set; }

    [Key(SizeKey)]
    [Description("Changing the size updates the object in place.")]
    public int? Size { get; set; }

    [Key(MetadataKey)]
    [RequiresReplace]
    [Description("A plain map. Changing its contents replaces the object.")]
    public Dictionary<string, string> Metadata { get; set; }

    [Key(LabelsKey)]
    [RequiresReplace]
    [Description("A map inside a wrapper. Changing its contents replaces the object.")]
    public WrappedValue<Dictionary<string, string>>? Labels { get; set; }

    [Key(NamesKey)]
    [RequiresReplace]
    [Description("A list inside a wrapper. Changing its contents replaces the object.")]
    public WrappedValue<string[]>? Names { get; set; }

    [Key(NetworkKey)]
    [RequiresReplace]
    [Description("A nested object inside a wrapper. Changing its contents replaces the object.")]
    public WrappedValue<ReplaceNetwork>? Network { get; set; }

    [Key(OpaqueKey)]
    [RequiresReplace]
    [MessagePackFormatter(typeof(OpaqueValueFormatter<,>))]
    [Description("A value whose type has only a property-level formatter. Changing it replaces the object.")]
    public OpaqueValue Opaque { get; set; }

    [Key(ZonesKey)]
    [RequiresReplace]
    [Description("A plain set. Its elements compare in any order.")]
    public HashSet<string> Zones { get; set; }

    [Key(WrappedZonesKey)]
    [RequiresReplace]
    [TerraformTypeOverride(typeof(WrappedValueFormatterFactory), TerraformType = typeof(HashSet<string>))]
    [Description("A set inside a wrapper. The type override tells the schema it is a set, so its elements compare in any order.")]
    public WrappedValue<HashSet<string>>? WrappedZones { get; set; }

    [IgnoreMember]
    [RequiresReplace]
    public string Ignored { get; set; }
}
