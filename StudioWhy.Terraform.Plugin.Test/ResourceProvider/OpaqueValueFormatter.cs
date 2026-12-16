using MessagePack;
using MessagePack.Formatters;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// Writes an <see cref="OpaqueValue"/> as its text, or nil.
/// </summary>
public sealed class OpaqueValueFormatter : IMessagePackFormatter<OpaqueValue>
{
    public void Serialize(ref MessagePackWriter writer, OpaqueValue value, MessagePackSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNil();
            return;
        }

        writer.Write(value.Text);
    }

    public OpaqueValue Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
    {
        if (reader.TryReadNil())
        {
            return null;
        }

        return new OpaqueValue(reader.ReadString());
    }
}
