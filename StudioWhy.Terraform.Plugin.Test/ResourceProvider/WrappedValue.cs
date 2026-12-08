using System.Collections.Generic;
using MessagePack;
using MessagePack.Formatters;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// A stand-in for the <c>Variable&lt;T&gt;</c> wrapper that providers use: a struct around one value whose
/// <see cref="Equals(WrappedValue{T})"/> asks <see cref="EqualityComparer{T}.Default"/>, so a wrapped map or list is equal only
/// when both wrappers hold the same instance. On the wire it is just the wrapped value.
/// </summary>
/// <typeparam name="T">The wrapped type.</typeparam>
[MessagePackFormatter(typeof(WrappedValueFormatter<>))]
public readonly record struct WrappedValue<T>
    where T : notnull
{
    public WrappedValue(T value)
    {
        Value = value;
    }

    public T Value { get; init; }

    public bool Equals(WrappedValue<T> other)
    {
        return EqualityComparer<T>.Default.Equals(Value, other.Value);
    }

    public override int GetHashCode()
    {
        return EqualityComparer<T>.Default.GetHashCode(Value);
    }
}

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
