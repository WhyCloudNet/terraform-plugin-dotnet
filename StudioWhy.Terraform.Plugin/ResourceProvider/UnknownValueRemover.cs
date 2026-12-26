using MessagePack;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// Replaces the unknown values of a MessagePack state with null. A computed value that is null is written as unknown (a
/// MessagePack extension of type 0), which is right for a plan but not for a state that is already stored. Terraform 1.9.8
/// rejects an unknown value in the response to UpgradeResourceState; OpenTofu accepts it.
/// </summary>
internal static class UnknownValueRemover
{
    /// <summary>
    /// Tells whether the state holds an unknown value anywhere.
    /// </summary>
    /// <param name="state">The MessagePack state.</param>
    /// <returns>True when at least one value is unknown.</returns>
    public static bool ContainsUnknown(ReadOnlyMemory<byte> state)
    {
        MessagePackReader reader = new MessagePackReader(state);
        try
        {
            return ContainsUnknown(ref reader);
        }
        finally
        {
            reader.Dispose();
        }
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

        MessagePackWriter writer = default;
        MessagePackReader reader = new MessagePackReader(state);
        try
        {
            CopyNext(ref reader, ref writer);
            return writer.ToArray();
        }
        finally
        {
            reader.Dispose();
            writer.Dispose();
        }
    }

    private static bool ContainsUnknown(ref MessagePackReader reader)
    {
        switch (reader.NextMessagePackType)
        {
            case MessagePackType.Extension:
                // Read the whole extension, header and payload, so that a longer payload is not read as MessagePack values.
                (sbyte typeCode, int length) = reader.ReadExtHeader();
                reader.ReadRaw(length);
                return typeCode == UnknownValueMarker.ExtensionTypeCode;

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
                (sbyte extensionTypeCode, int extensionLength) = reader.ReadExtHeader();
                byte[] payload = reader.ReadRaw(extensionLength);
                if (extensionTypeCode == UnknownValueMarker.ExtensionTypeCode)
                {
                    writer.WriteNil();
                }
                else
                {
                    writer.WriteExtHeader(extensionTypeCode, extensionLength);
                    writer.WriteRaw(payload);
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
