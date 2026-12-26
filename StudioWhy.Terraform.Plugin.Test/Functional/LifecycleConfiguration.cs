using System.ComponentModel;
using MessagePack;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

/// <summary>
/// The provider configuration of the lifecycle test provider.
/// </summary>
[MessagePackObject]
public class LifecycleConfiguration
{
    [Key("endpoint")]
    [Description("An optional endpoint. It has to be an https address.")]
    public string Endpoint { get; set; }
}
