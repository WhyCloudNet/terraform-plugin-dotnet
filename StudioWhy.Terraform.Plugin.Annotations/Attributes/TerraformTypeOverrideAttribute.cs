using System.Diagnostics.CodeAnalysis;
using MessagePack;
using MessagePack.Formatters;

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

    required public Type TerraformType { get; init; }
}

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
