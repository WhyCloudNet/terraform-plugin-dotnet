using System.Diagnostics.CodeAnalysis;
using MessagePack.Formatters;

namespace StudioWhy.Terraform.Plugin.Annotations.Attributes;

/// <summary>
/// <inheritdoc/>
/// </summary>
[AttributeUsage(ValidAttributeTargets)]
public class TerraformTypeOverrideAttribute<TTerraformType, TFormatterType> : TerraformTypeOverrideAttribute
    where TFormatterType : IMessagePackFormatter
{
    [SetsRequiredMembers]
    public TerraformTypeOverrideAttribute()
        : base(typeof(TTerraformType), typeof(TFormatterType))
    {
    }
}
