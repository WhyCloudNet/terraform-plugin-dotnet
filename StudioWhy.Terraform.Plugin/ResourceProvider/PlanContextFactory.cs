using System.Text.Json;
using MessagePack;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// Builds the <see cref="PlanContext{T}"/> of a PlanResourceChange request from the configuration it carries. The tfplugin5 and tfplugin6 hosts share it.
/// Nothing is read until the provider asks, so a provider that ignores the context is not affected by what the configuration holds.
/// </summary>
internal static class PlanContextFactory
{
    private const sbyte UnknownExtensionTypeCode = 0;
    private const string NoConfigMessage = "The plan request carried no configuration.";

    /// <summary>
    /// Creates the context of a plan request.
    /// </summary>
    /// <typeparam name="T">The resource type.</typeparam>
    /// <param name="msgpack">The configuration as MessagePack, which is how Terraform sends it. Empty when it is not sent that way.</param>
    /// <param name="json">The configuration as JSON. Empty when it is not sent that way.</param>
    /// <param name="serializer">Reads the configuration into the resource type.</param>
    /// <param name="attributeResolver">Gives the Terraform attribute name of a property.</param>
    /// <returns>The context. Its configuration cannot be read when the request carried none.</returns>
    public static PlanContext<T> Create<T>(ReadOnlyMemory<byte> msgpack, ReadOnlyMemory<byte> json, IDynamicValueSerializer serializer, ITerraformAttributeResolver attributeResolver)
    {
        if (!msgpack.IsEmpty)
        {
            return new PlanContext<T>(
                () => serializer.DeserializeMsgPack<T>(UnknownValueRemover.ReplaceWithNull(msgpack.ToArray())),
                () => ReadStatesFromMsgPack(msgpack),
                attributeResolver);
        }

        if (!json.IsEmpty)
        {
            return new PlanContext<T>(
                () => serializer.DeserializeJson<T>(json),
                () => ReadStatesFromJson(json),
                attributeResolver);
        }

        return new PlanContext<T>(
            () => throw new InvalidOperationException(NoConfigMessage),
            () => throw new InvalidOperationException(NoConfigMessage),
            attributeResolver);
    }

    private static IReadOnlyDictionary<string, ConfigValueState> ReadStatesFromMsgPack(ReadOnlyMemory<byte> msgpack)
    {
        Dictionary<string, ConfigValueState> states = new Dictionary<string, ConfigValueState>();
        MessagePackReader reader = new MessagePackReader(msgpack);
        try
        {
            if (reader.TryReadNil())
            {
                return states;
            }

            int length = reader.ReadMapHeader();
            for (int index = 0; index < length; index++)
            {
                string name = reader.ReadString() ?? throw new InvalidOperationException("The configuration has an attribute without a name.");
                states[name] = ReadStateOfNextValue(ref reader);
            }

            return states;
        }
        finally
        {
            reader.Dispose();
        }
    }

    private static ConfigValueState ReadStateOfNextValue(ref MessagePackReader reader)
    {
        if (reader.TryReadNil())
        {
            return ConfigValueState.Null;
        }

        if (reader.NextMessagePackType == MessagePackType.Extension)
        {
            // The whole extension is read, header and payload, so that the next attribute starts in the right place.
            (sbyte typeCode, int length) = reader.ReadExtHeader();
            reader.ReadRaw(length);
            return typeCode == UnknownExtensionTypeCode ? ConfigValueState.Unknown : ConfigValueState.Known;
        }

        reader.Skip();
        return ConfigValueState.Known;
    }

    private static IReadOnlyDictionary<string, ConfigValueState> ReadStatesFromJson(ReadOnlyMemory<byte> json)
    {
        // JSON has no way to say that a value is unknown, so an attribute is null or known.
        Dictionary<string, ConfigValueState> states = new Dictionary<string, ConfigValueState>();
        using JsonDocument document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                states[property.Name] = property.Value.ValueKind == JsonValueKind.Null ? ConfigValueState.Null : ConfigValueState.Known;
            }
        }

        return states;
    }
}
