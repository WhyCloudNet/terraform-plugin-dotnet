using System;
using MessagePack;

namespace StudioWhy.Terraform.Plugin.Test.Serialization;

internal sealed class UnknownFormatter : MessagePack.Formatters.IMessagePackFormatter<Unknown>, MessagePack.IFormatterResolver
{
    public Unknown Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
    {
        throw new NotSupportedException();
    }

    public void Serialize(ref MessagePackWriter writer, Unknown value, MessagePackSerializerOptions options)
    {
        writer.WriteExtensionFormat(new ExtensionResult(0, new byte[1]));
    }

    public MessagePack.Formatters.IMessagePackFormatter<T> GetFormatter<T>()
    {
        return typeof(T) == typeof(Unknown) ? (MessagePack.Formatters.IMessagePackFormatter<T>)(object)this : null;
    }
}
