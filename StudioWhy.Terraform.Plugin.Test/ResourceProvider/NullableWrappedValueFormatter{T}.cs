using MessagePack;
using MessagePack.Formatters;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// Writes an optional <see cref="WrappedValue{T}"/> as the value it wraps, or nil. A property uses it through
/// <c>TerraformTypeOverride</c>, which also tells the schema builder the Terraform type of the wrapped value.
/// </summary>
/// <typeparam name="T">The wrapped type.</typeparam>
public sealed class NullableWrappedValueFormatter<T> : IMessagePackFormatter<WrappedValue<T>?>
    where T : notnull
{
    public void Serialize(ref MessagePackWriter writer, WrappedValue<T>? value, MessagePackSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNil();
            return;
        }

        options.Resolver.GetFormatterWithVerify<T>().Serialize(ref writer, value.Value.Value, options);
    }

    public WrappedValue<T>? Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
    {
        if (reader.TryReadNil())
        {
            return null;
        }

        return new WrappedValue<T>(options.Resolver.GetFormatterWithVerify<T>().Deserialize(ref reader, options));
    }
}
