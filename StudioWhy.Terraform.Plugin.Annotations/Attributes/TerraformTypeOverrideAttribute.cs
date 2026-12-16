using System.Diagnostics.CodeAnalysis;
using MessagePack;

namespace StudioWhy.Terraform.Plugin.Annotations.Attributes;

/// <summary>
/// Indicates that we should override the type of a property with another type.
/// </summary>
[AttributeUsage(ValidAttributeTargets)]
public class TerraformTypeOverrideAttribute : MessagePackFormatterAttribute
{
    public const AttributeTargets ValidAttributeTargets = AttributeTargets.Property | AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum;

    [SetsRequiredMembers]
    public TerraformTypeOverrideAttribute(Type terraformType, Type messagePackFormatterType)
        : base(messagePackFormatterType)
    {
        TerraformType = terraformType;
    }

    public required Type TerraformType { get; init; }
}
