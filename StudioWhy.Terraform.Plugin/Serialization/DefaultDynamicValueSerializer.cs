using System.Text.Json;
using MessagePack;

namespace StudioWhy.Terraform.Plugin.Serialization;

public sealed class DefaultDynamicValueSerializer : IDynamicValueSerializer
{
    private static readonly MessagePackSerializerOptions DefaultMsgPackOptions = CreateMsgPackOptions(MessagePackFormatterFactory.Default);

    private readonly MessagePackSerializerOptions _msgPackOptions;

    public DefaultDynamicValueSerializer()
    {
        _msgPackOptions = DefaultMsgPackOptions;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultDynamicValueSerializer"/> class that asks the given factories for a
    /// formatter before the default chain. MessagePack 4 does not generate a type-level formatter for a generic type, such as
    /// a wrapper around a value, so such a type is served by a factory here.
    /// </summary>
    /// <param name="formatterFactories">The factories to ask first, in order. None uses the default chain only.</param>
    public DefaultDynamicValueSerializer(IEnumerable<MessagePackFormatterFactory> formatterFactories)
    {
        MessagePackFormatterFactory[] factories = formatterFactories.ToArray();
        _msgPackOptions = factories.Length == 0
            ? DefaultMsgPackOptions
            : CreateMsgPackOptions(MessagePackFormatterFactory.Combine([.. factories, MessagePackFormatterFactory.Default]));
    }

    public T DeserializeJson<T>(ReadOnlyMemory<byte> value)
    {
        return JsonSerializer.Deserialize<T>(value.Span, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
             ?? throw new InvalidOperationException("Invalid Json provided");
    }

    public T DeserializeMsgPack<T>(ReadOnlyMemory<byte> value)
    {
        return MessagePackSerializer.Deserialize<T>(value.Span, _msgPackOptions);
    }

    byte[] IDynamicValueSerializer.SerializeMsgPack<T>(T value)
    {
        return MessagePackSerializer.Serialize(value, _msgPackOptions);
    }

    // MessagePack 2 did not check nullable annotations or required members, so neither does this, and a value Terraform
    // sends reads the same way it did.
    private static MessagePackSerializerOptions CreateMsgPackOptions(MessagePackFormatterFactory factory)
    {
        return new MessagePackSerializerOptions(
            new MessagePackFormatterResolver(factory)
            {
                ValidateNullableAnnotations = false,
                ValidateRequiredMembers = false,
            });
    }
}
