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

/// <summary>
/// <inheritdoc/>
/// </summary>
/// <typeparam name="T">The <see cref="Type"/> use by <see cref="MessagePackFormatterAttribute"/>.</typeparam>
[AttributeUsage(AttributeTargets.Property)]
public class ComputedAttribute<T> : ComputedAttribute
{
    public ComputedAttribute()
        : base(typeof(T))
    {
    }
}
