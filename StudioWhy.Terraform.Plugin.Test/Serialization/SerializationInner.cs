using MessagePack;

namespace StudioWhy.Terraform.Plugin.Test.Serialization;

[MessagePackObject]
public class SerializationInner
{
    [Key("label")]
    public string Label { get; set; }
}
