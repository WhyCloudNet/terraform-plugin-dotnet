using MessagePack;

namespace StudioWhy.Terraform.Plugin.Test.Schemas.Types;

[MessagePackObject]
internal class TestObjectWithNestedObject
{
    [Key("title")]
    public string Title { get; set; }

    [Key("inner")]
    public TestObjectNoOptionalAttributes Inner { get; set; }
}
