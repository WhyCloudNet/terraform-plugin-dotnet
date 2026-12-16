using MessagePack;

namespace StudioWhy.Terraform.Plugin.Annotations.Attributes;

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
