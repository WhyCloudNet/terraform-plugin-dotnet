using MessagePack;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// A nested object for the RequiresReplace tests.
/// </summary>
[MessagePackObject]
public class ReplaceNetwork
{
    public const string NameKey = "name";
    public const string CidrKey = "cidr";

    [Key(NameKey)]
    public string Name { get; set; }

    [Key(CidrKey)]
    public string Cidr { get; set; }
}
