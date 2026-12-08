using MessagePack;
using MessagePack.Formatters;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// A value type with no type-level MessagePack formatter. A property of this type can only be written through a
/// property-level <see cref="MessagePackFormatterAttribute"/>, so it cannot be serialized on its own by its declared type.
/// It is equal by value, as a record.
/// </summary>
/// <param name="Text">The text the value holds.</param>
public sealed record OpaqueValue(string Text);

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
