using MessagePack;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

[MessagePackObject]
internal class UnversionedSchemaExample
{
    [Key("plain")]
    [System.ComponentModel.Description("Plain.")]
    public string Plain { get; set; }
}
