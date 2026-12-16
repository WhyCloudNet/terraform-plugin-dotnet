using MessagePack;
using SerializerFoundation;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// Writes an optional <see cref="WrappedValue{T}"/> as the value it wraps, or nil. A property uses it through
/// <c>TerraformTypeOverride</c> and <see cref="WrappedValueFormatterFactory"/>, which also tells the schema builder the
/// Terraform type of the wrapped value.
/// </summary>
/// <typeparam name="TWriteBuffer">The buffer that MessagePack writes to.</typeparam>
/// <typeparam name="TReadBuffer">The buffer that MessagePack reads from.</typeparam>
/// <typeparam name="T">The wrapped type.</typeparam>
public sealed class NullableWrappedValueFormatter<TWriteBuffer, TReadBuffer, T> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, WrappedValue<T>?>
    where TWriteBuffer : struct, IWriteBuffer, allows ref struct
    where TReadBuffer : struct, IReadBuffer, allows ref struct
    where T : notnull
{
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, T> _valueFormatter;

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        _valueFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, T>();
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, WrappedValue<T>? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        state.Enter();
        _valueFormatter.Serialize(ref buffer, ref state, value.Value.Value);
        state.Exit();
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref WrappedValue<T>? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        T inner = default;
        state.Enter();
        _valueFormatter.Deserialize(ref buffer, ref state, ref inner);
        state.Exit();
        value = new WrappedValue<T>(inner);
    }
}
