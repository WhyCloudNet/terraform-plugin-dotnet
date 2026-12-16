using MessagePack;
using SerializerFoundation;

namespace StudioWhy.Terraform.Plugin.Serialization;

/// <summary>
/// Writes a string that Terraform computes: null is written as the unknown value (a MessagePack extension of type 0), and
/// both nil and the unknown value read back as null.
/// </summary>
/// <typeparam name="TWriteBuffer">The buffer that MessagePack writes to.</typeparam>
/// <typeparam name="TReadBuffer">The buffer that MessagePack reads from.</typeparam>
public sealed class ComputedStringValueFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, string?>
    where TWriteBuffer : struct, IWriteBuffer, allows ref struct
    where TReadBuffer : struct, IReadBuffer, allows ref struct
{
    private const sbyte UnknownExtensionTypeCode = 0;

    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, string?>? _stringFormatter;

    private static ReadOnlySpan<byte> UnknownExtensionPayload => new byte[] { 0 };

    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, string?> StringFormatter => _stringFormatter
        ?? throw new InvalidOperationException($"{nameof(Initialize)} must be called before the formatter is used.");

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        _stringFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string?>();
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, string? value)
    {
        if (value is null)
        {
            buffer.WriteExtHeader(UnknownExtensionTypeCode, UnknownExtensionPayload.Length);
            buffer.WriteRaw(UnknownExtensionPayload);
            return;
        }

        StringFormatter.Serialize(ref buffer, ref state, value);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref string? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        if (buffer.TryReadExtHeader(UnknownExtensionTypeCode, out int length))
        {
            if (length > buffer.BytesRemaining)
            {
                throw new MessagePackSerializationException("The unknown value extension is longer than the data that is left.");
            }

            buffer.Advance(length);
            value = null;
            return;
        }

        StringFormatter.Deserialize(ref buffer, ref state, ref value);
    }
}
