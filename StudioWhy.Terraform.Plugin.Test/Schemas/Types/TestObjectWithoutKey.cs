using MessagePack;

namespace StudioWhy.Terraform.Plugin.Test.Schemas.Types;

[MessagePackObject]
internal class TestObjectWithoutKey
{
    public string Unkeyed { get; set; }
}
