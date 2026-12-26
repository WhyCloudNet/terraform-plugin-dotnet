using System.Collections.Generic;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// A stand-in for the <c>Variable&lt;T&gt;</c> wrapper that providers use: a struct around one value whose
/// <see cref="Equals(WrappedValue{T})"/> asks <see cref="EqualityComparer{T}.Default"/>, so a wrapped map or list is equal only
/// when both wrappers hold the same instance. On the wire it is just the wrapped value. MessagePack 4 does not generate a
/// type-level formatter for a generic type, so the formatter comes from <see cref="WrappedValueFormatterFactory"/> in the
/// serializer chain, or on a property.
/// </summary>
/// <typeparam name="T">The wrapped type.</typeparam>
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
