using System.Collections.Generic;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.Test.Serialization;

[MessagePackObject]
public class SerializationExample
{
    [Key("id")]
    [Computed(typeof(ComputedStringValueFormatter))]
    public string Id { get; set; }

    [Key("name")]
    public string Name { get; set; }

    [Key("count")]
    public int Count { get; set; }

    [Key("enabled")]
    public bool Enabled { get; set; }

    [Key("optionalCount")]
    public int? OptionalCount { get; set; }

    [Key("items")]
    public List<string> Items { get; set; }

    [Key("counts")]
    public Dictionary<string, int> Counts { get; set; }

    [Key("inner")]
    public SerializationInner Inner { get; set; }
}
