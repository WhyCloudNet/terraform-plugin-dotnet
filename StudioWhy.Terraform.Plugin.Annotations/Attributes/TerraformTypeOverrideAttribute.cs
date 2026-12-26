using MessagePack;

namespace StudioWhy.Terraform.Plugin.Annotations.Attributes;

/// <summary>
/// Indicates that we should override the type of a property with another type.
/// The formatter comes first, so that the MessagePack source generator, which reads the first <see cref="Type"/> argument
/// of a <see cref="MessagePackFormatterAttribute"/>, finds it; the Terraform type is the named <see cref="TerraformType"/>.
/// </summary>
[AttributeUsage(ValidAttributeTargets)]
public class TerraformTypeOverrideAttribute : MessagePackFormatterAttribute
{
    public const AttributeTargets ValidAttributeTargets = AttributeTargets.Property | AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum;

    /// <summary>
    /// Initializes a new instance of the <see cref="TerraformTypeOverrideAttribute"/> class.
    /// </summary>
    /// <param name="messagePackFormatterType">A <see cref="MessagePackFormatterFactory"/>, or a formatter left open over the buffer pair, such as <c>typeof(MyFormatter&lt;,&gt;)</c>.</param>
    public TerraformTypeOverrideAttribute(Type messagePackFormatterType)
        : base(messagePackFormatterType)
    {
    }

    public required Type TerraformType { get; init; }
}
