using System.Diagnostics.CodeAnalysis;

namespace StudioWhy.Terraform.Plugin.Annotations.Attributes;

/// <summary>
/// <inheritdoc/>
/// </summary>
[AttributeUsage(ValidAttributeTargets)]
public class TerraformTypeOverrideAttribute<TTerraformType> : TerraformTypeOverrideAttribute
{
    [SetsRequiredMembers]
    public TerraformTypeOverrideAttribute(Type messagePackFormatterType)
        : base(typeof(TTerraformType), messagePackFormatterType)
    {
    }
}
