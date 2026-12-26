using MessagePack;

namespace StudioWhy.Terraform.Plugin.Test.Schemas.Types;

[MessagePackObject]
internal class TestObjectWithIgnoredMember
{
    [Key("kept")]
    public string Kept { get; set; }

    [IgnoreMember]
    public string Skipped { get; set; }
}
