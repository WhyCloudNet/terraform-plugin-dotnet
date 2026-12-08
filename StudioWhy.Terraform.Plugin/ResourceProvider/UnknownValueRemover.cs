using System.Buffers;
using MessagePack;

namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// Replaces the unknown values of a MessagePack state with null. A computed value that is null is written as unknown (a
/// MessagePack extension of type 0), which is right for a plan but not for a state that is already stored. Terraform 1.9.8
/// rejects an unknown value in the response to UpgradeResourceState; OpenTofu accepts it.
/// </summary>
internal static class UnknownValueRemover
{
    private const sbyte UnknownExtensionTypeCode = 0;

    /// <summary>
    /// Tells whether the state holds an unknown value anywhere.
    /// </summary>
    /// <param name="state">The MessagePack state.</param>
    /// <returns>True when at least one value is unknown.</returns>
    public static bool ContainsUnknown(ReadOnlyMemory<byte> state)
    {
        MessagePackReader reader = new MessagePackReader(state);
        return ContainsUnknown(ref reader);
    }

    /// <summary>
    /// Returns the state with every unknown value written as null. A state without an unknown value is returned as it is.
    /// </summary>
    /// <param name="state">The MessagePack state.</param>
    /// <returns>The state without unknown values.</returns>
    public static byte[] ReplaceWithNull(byte[] state)
    {
        if (!ContainsUnknown(state))
        {
            return state;
        }

        ArrayBufferWriter<byte> buffer = new ArrayBufferWriter<byte>();
        MessagePackWriter writer = new MessagePackWriter(buffer);
        MessagePackReader reader = new MessagePackReader(state);
        CopyNext(ref reader, ref writer);
        writer.Flush();
        return buffer.WrittenSpan.ToArray();
    }

    private static bool ContainsUnknown(ref MessagePackReader reader)
    {
        switch (reader.NextMessagePackType)
        {
            case MessagePackType.Extension:
                // Read the whole extension, header and payload, so that a longer payload is not read as MessagePack values.
                ExtensionResult extension = reader.ReadExtensionFormat();
                return extension.TypeCode == UnknownExtensionTypeCode;

            case MessagePackType.Map:
                int mapLength = reader.ReadMapHeader();
                bool mapHasUnknown = false;
                for (int index = 0; index < mapLength * 2; index++)
                {
                    mapHasUnknown |= ContainsUnknown(ref reader);
                }

                return mapHasUnknown;

            case MessagePackType.Array:
                int arrayLength = reader.ReadArrayHeader();
                bool arrayHasUnknown = false;
                for (int index = 0; index < arrayLength; index++)
                {
                    arrayHasUnknown |= ContainsUnknown(ref reader);
                }

                return arrayHasUnknown;

            default:
                reader.Skip();
                return false;
        }
    }

    private static void CopyNext(ref MessagePackReader reader, ref MessagePackWriter writer)
    {
        switch (reader.NextMessagePackType)
        {
            case MessagePackType.Extension:
                ExtensionResult extension = reader.ReadExtensionFormat();
                if (extension.TypeCode == UnknownExtensionTypeCode)
                {
                    writer.WriteNil();
                }
                else
                {
                    writer.WriteExtensionFormat(extension);
                }

                break;

            case MessagePackType.Map:
                int mapLength = reader.ReadMapHeader();
                writer.WriteMapHeader(mapLength);
                for (int index = 0; index < mapLength * 2; index++)
                {
                    CopyNext(ref reader, ref writer);
                }

                break;

            case MessagePackType.Array:
                int arrayLength = reader.ReadArrayHeader();
                writer.WriteArrayHeader(arrayLength);
                for (int index = 0; index < arrayLength; index++)
                {
                    CopyNext(ref reader, ref writer);
                }

                break;

            default:
                writer.WriteRaw(reader.ReadRaw());
                break;
        }
    }
}
