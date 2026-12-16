using MessagePack;

namespace StudioWhy.Terraform.Plugin.Annotations.Attributes;

/// <summary>
/// <inheritdoc/>
/// </summary>
/// <typeparam name="T">The <see cref="MessagePackFormatterFactory"/> that <see cref="MessagePackFormatterAttribute"/> uses.</typeparam>
[AttributeUsage(AttributeTargets.Property)]
public class ComputedAttribute<T> : ComputedAttribute
    where T : MessagePackFormatterFactory
{
    public ComputedAttribute()
        : base(typeof(T))
    {
    }
}
