using System;
using System.Collections.Generic;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

[SchemaVersion(1)]
[MessagePackObject]
internal class CollectionSchemaExample
{
    [Key("names")]
    [System.ComponentModel.Description("A list.")]
    public List<string> Names { get; set; }

    [Key("tags")]
    [System.ComponentModel.Description("A set.")]
    public HashSet<string> Tags { get; set; }

    [Key("limits")]
    [System.ComponentModel.Description("A map.")]
    public Dictionary<string, int> Limits { get; set; }

    [Key("pair")]
    [System.ComponentModel.Description("A tuple.")]
    public Tuple<int, string> Pair { get; set; }
}
