using MessagePack;

namespace StudioWhy.Terraform.Plugin.Annotations.Attributes;

/// <summary>
/// Indicates that a value is "known after apply".
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class ComputedAttribute : MessagePackFormatterAttribute
{
    public ComputedAttribute(Type formatterType)
        : base(formatterType)
    {
    }
}
