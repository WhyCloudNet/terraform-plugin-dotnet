using System.Diagnostics.CodeAnalysis;
using StudioWhy.Terraform.Plugin.Annotations.Enums;
using StudioWhy.Terraform.Plugin.Annotations.Interfaces;

namespace StudioWhy.Terraform.Plugin.Annotations.Attributes;

/// <summary>
/// Indicates that we should override the type of a property with a simple type.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Class | AttributeTargets.Struct)]
public class TerraformTypeOverrideAttribute : Attribute, ITerraformTypeOverride
{
    [SetsRequiredMembers]
    public TerraformTypeOverrideAttribute(TerraformTypeOverride terraformType)
    {
        TerraformType = terraformType;
    }

    required public TerraformTypeOverride TerraformType { get; init; }
}
