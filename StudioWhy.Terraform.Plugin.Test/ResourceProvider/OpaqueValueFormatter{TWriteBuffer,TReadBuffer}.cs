using MessagePack;
using SerializerFoundation;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// Writes an <see cref="OpaqueValue"/> as its text, or nil.
/// </summary>
/// <typeparam name="TWriteBuffer">The buffer that MessagePack writes to.</typeparam>
/// <typeparam name="TReadBuffer">The buffer that MessagePack reads from.</typeparam>
public sealed class OpaqueValueFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, OpaqueValue>
    where TWriteBuffer : struct, IWriteBuffer, allows ref struct
    where TReadBuffer : struct, IReadBuffer, allows ref struct
{
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, string> _stringFormatter;

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        _stringFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string>();
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, OpaqueValue value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        _stringFormatter.Serialize(ref buffer, ref state, value.Text);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref OpaqueValue value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        string text = null;
        _stringFormatter.Deserialize(ref buffer, ref state, ref text);
        value = new OpaqueValue(text);
    }
}
