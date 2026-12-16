using System.Collections.Concurrent;
using System.Reflection;
using MessagePack;
using StudioWhy.Terraform.Plugin.Schemas.Types;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// Compares two values of an attribute by what Terraform would see: their MessagePack form. The value is written with the
/// serializer the host uses, so a wrapper such as <c>Variable&lt;T&gt;</c> compares as the value it wraps, and a map, list,
/// set or nested object compares by its contents, never by reference.
/// The Terraform type of the attribute, from the schema, tells a set from a list, because both are arrays on the wire:
/// the entries of a map and the elements of a set compare in any order, and a list or tuple compares in order.
/// Without a Terraform type, arrays compare in order.
/// A type that the serializer cannot write on its own, such as one that only has a property-level formatter, falls back to
/// <see cref="object.Equals(object)"/>, so it never fails the plan.
/// </summary>
internal sealed class WireValueComparer
{
    private const string StringKeyPrefix = "s:";
    private const string NoFormatterMessageStart = "Type '";
    private const string NoFormatterMessageMiddle = "' is not found in ";

    private static readonly MethodInfo SerializeMethod = typeof(IDynamicValueSerializer).GetMethod(nameof(IDynamicValueSerializer.SerializeMsgPack))
        ?? throw new InvalidOperationException($"{nameof(IDynamicValueSerializer)} has no {nameof(IDynamicValueSerializer.SerializeMsgPack)} method.");

    private readonly IDynamicValueSerializer _serializer;
    private readonly ConcurrentDictionary<Type, bool> _typesWithoutWireForm = new ConcurrentDictionary<Type, bool>();

    public WireValueComparer(IDynamicValueSerializer serializer)
    {
        _serializer = serializer;
    }

    /// <summary>
    /// Tells whether two values of the same property are the same to Terraform.
    /// </summary>
    /// <param name="declaredType">The type of the property, which picks the MessagePack formatter, as it does for the whole resource.</param>
    /// <param name="terraformType">The Terraform type of the attribute from the schema, or null when it is not known.</param>
    /// <param name="first">The first value, or null.</param>
    /// <param name="second">The second value, or null.</param>
    /// <returns>True when both are null or both have the same wire form.</returns>
    public bool AreEqual(Type declaredType, TerraformType? terraformType, object? first, object? second)
    {
        if (first is null || second is null)
        {
            return first is null && second is null;
        }

        if (IsSimple(first))
        {
            return first.Equals(second);
        }

        if (_typesWithoutWireForm.ContainsKey(declaredType))
        {
            return first.Equals(second);
        }

        byte[]? firstBytes = TrySerialize(declaredType, first);
        byte[]? secondBytes = firstBytes is null ? null : TrySerialize(declaredType, second);
        if (firstBytes is null || secondBytes is null)
        {
            // No formatter can write this type on its own (for example, its formatter is set on the property only).
            _typesWithoutWireForm.TryAdd(declaredType, true);
            return first.Equals(second);
        }

        return Canonicalize(terraformType, firstBytes) == Canonicalize(terraformType, secondBytes);
    }

    /// <summary>
    /// Tells whether an exception is MessagePack 4's report of a type that no formatter serves: an <see cref="InvalidOperationException"/>
    /// whose message is "Type '&lt;name&gt;' is not found in &lt;resolver&gt; (TWriteBuffer: ...". Any other <see cref="InvalidOperationException"/>,
    /// such as one a formatter throws, is not matched.
    /// </summary>
    private static bool IsNoFormatterFailure(InvalidOperationException exception)
    {
        return exception.Message.StartsWith(NoFormatterMessageStart, StringComparison.Ordinal)
            && exception.Message.Contains(NoFormatterMessageMiddle, StringComparison.Ordinal);
    }

    /// <summary>
    /// Writes a value with the serializer, by its declared type. The reflected call does not wrap what the serializer throws,
    /// so an exception that is not a missing formatter reaches the caller as it was thrown.
    /// </summary>
    /// <returns>The bytes, or null when no formatter can write the declared type on its own.</returns>
    private byte[]? TrySerialize(Type declaredType, object value)
    {
        object? result;
        try
        {
            result = SerializeMethod.MakeGenericMethod(declaredType).Invoke(_serializer, BindingFlags.DoNotWrapExceptions, null, new[] { value }, null);
        }
        catch (MessagePackSerializationException)
        {
            return null;
        }
        catch (InvalidOperationException exception) when (IsNoFormatterFailure(exception))
        {
            return null;
        }

        return result as byte[]
            ?? throw new InvalidOperationException($"The serializer returned no bytes for a value of type {declaredType.Name}.");
    }

    private static bool IsSimple(object value)
    {
        return value is string || value.GetType().IsPrimitive || value.GetType().IsEnum || value is decimal;
    }

    private static string CanonicalizeNext(ref MessagePackReader reader, TerraformType? terraformType)
    {
        switch (reader.NextMessagePackType)
        {
            case MessagePackType.Map:
                int mapLength = reader.ReadMapHeader();
                List<KeyValuePair<string, string>> entries = new List<KeyValuePair<string, string>>(mapLength);
                for (int index = 0; index < mapLength; index++)
                {
                    string? keyText = reader.NextMessagePackType == MessagePackType.String ? reader.ReadString() : null;
                    string key = keyText is null ? CanonicalizeNext(ref reader, null) : StringKeyPrefix + keyText;
                    string value = CanonicalizeNext(ref reader, ValueTypeOf(terraformType, keyText));
                    entries.Add(new KeyValuePair<string, string>(key, value));
                }

                entries.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));
                return "{" + string.Join(",", entries.Select(entry => entry.Key + ":" + entry.Value)) + "}";

            case MessagePackType.Array:
                int arrayLength = reader.ReadArrayHeader();
                List<string> items = new List<string>(arrayLength);
                for (int index = 0; index < arrayLength; index++)
                {
                    items.Add(CanonicalizeNext(ref reader, ElementTypeOf(terraformType, index)));
                }

                if (terraformType is TerraformType.TfSet)
                {
                    items.Sort(string.CompareOrdinal);
                    return "set[" + string.Join(",", items) + "]";
                }

                return "[" + string.Join(",", items) + "]";

            case MessagePackType.Extension:
                (sbyte typeCode, int length) = reader.ReadExtHeader();
                return $"ext{typeCode}:{Convert.ToHexString(reader.ReadRaw(length))}";

            default:
                return Convert.ToHexString(reader.ReadRaw());
        }
    }

    private static TerraformType? ValueTypeOf(TerraformType? terraformType, string? key)
    {
        return terraformType switch
        {
            TerraformType.TfMap map => map.ValueType,
            TerraformType.TfObject tfObject when key is not null && tfObject.Attributes.TryGetValue(key, out TerraformType? attributeType) => attributeType,
            _ => null,
        };
    }

    private static TerraformType? ElementTypeOf(TerraformType? terraformType, int index)
    {
        return terraformType switch
        {
            TerraformType.TfList list => list.ValueType,
            TerraformType.TfSet set => set.ValueType,
            TerraformType.TfTuple tuple when index < tuple.ElementTypes.Count => tuple.ElementTypes[index],
            _ => null,
        };
    }

    private static string Canonicalize(TerraformType? terraformType, byte[] bytes)
    {
        MessagePackReader reader = new MessagePackReader(bytes);
        try
        {
            return CanonicalizeNext(ref reader, terraformType);
        }
        finally
        {
            reader.Dispose();
        }
    }
}
