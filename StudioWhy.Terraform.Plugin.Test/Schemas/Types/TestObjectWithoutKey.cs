namespace StudioWhy.Terraform.Plugin.Test.Schemas.Types;

internal class TestObjectWithoutKey : InheritedMessagePackObject
{
    public string Unkeyed { get; set; }
}
