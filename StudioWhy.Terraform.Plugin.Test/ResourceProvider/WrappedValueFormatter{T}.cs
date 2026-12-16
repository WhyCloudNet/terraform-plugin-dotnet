using MessagePack;
using MessagePack.Formatters;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// Writes a <see cref="WrappedValue{T}"/> as the value it wraps.
/// </summary>
/// <typeparam name="T">The wrapped type.</typeparam>
public sealed class WrappedValueFormatter<T> : IMessagePackFormatter<WrappedValue<T>>
    where T : notnull
{
    public void Serialize(ref MessagePackWriter writer, WrappedValue<T> value, MessagePackSerializerOptions options)
    {
        options.Resolver.GetFormatterWithVerify<T>().Serialize(ref writer, value.Value, options);
    }

    public WrappedValue<T> Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
    {
        return new WrappedValue<T>(options.Resolver.GetFormatterWithVerify<T>().Deserialize(ref reader, options));
    }
}
