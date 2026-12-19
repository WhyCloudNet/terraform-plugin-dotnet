using System;
using MessagePack;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// Serves the formatters of <see cref="WrappedValue{T}"/> and of an optional <see cref="WrappedValue{T}"/>, for any wrapped
/// type. MessagePack 4 does not generate a type-level formatter for a generic type, so a serializer puts this factory in
/// its chain, the way a provider registers the factory of its own <c>Variable&lt;T&gt;</c>.
/// </summary>
public sealed partial class WrappedValueFormatterFactory : MessagePackFormatterFactory
{
    public override object CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
    {
        Type underlyingType = type.GetNullableUnderlyingType();
        Type wrappedType = underlyingType ?? type;
        if (wrappedType.IsGenericType == false || wrappedType.GetGenericTypeDefinition() != typeof(WrappedValue<>))
        {
            return null;
        }

        Type formatterDefinition = underlyingType is null ? typeof(WrappedValueFormatter<,,>) : typeof(NullableWrappedValueFormatter<,,>);
        return Activator.CreateInstance(formatterDefinition.MakeGenericType(typeof(TWriteBuffer), typeof(TReadBuffer), wrappedType.GetGenericArguments()[0]));
    }
}
