using System.Buffers;
using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using MessagePack;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// Compares two values of an attribute by what Terraform would see: their MessagePack form. The value is written with the
/// serializer the host uses, so a wrapper such as <c>Variable&lt;T&gt;</c> compares as the value it wraps, and a map, list
/// or nested object compares by its contents, never by reference. The entries of a map compare in any order.
/// A list, and a set (which is a list on the wire), compare in order.
/// A type that the serializer cannot write on its own, such as one that only has a property-level formatter, falls back to
/// <see cref="object.Equals(object)"/>, so it never fails the plan.
/// </summary>
internal sealed class WireValueComparer
{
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
    /// <param name="first">The first value, or null.</param>
    /// <param name="second">The second value, or null.</param>
    /// <returns>True when both are null or both have the same wire form.</returns>
    public bool AreEqual(Type declaredType, object? first, object? second)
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

        try
        {
            return Canonicalize(declaredType, first) == Canonicalize(declaredType, second);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is MessagePackSerializationException)
        {
            // No formatter can write this type on its own (for example, its formatter is set on the property only).
            _typesWithoutWireForm.TryAdd(declaredType, true);
            return first.Equals(second);
        }
    }

    private static bool IsSimple(object value)
    {
        return value is string || value.GetType().IsPrimitive || value.GetType().IsEnum || value is decimal;
    }

    private static string CanonicalizeNext(ref MessagePackReader reader)
    {
        switch (reader.NextMessagePackType)
        {
            case MessagePackType.Map:
                int mapLength = reader.ReadMapHeader();
                List<KeyValuePair<string, string>> entries = new List<KeyValuePair<string, string>>(mapLength);
                for (int index = 0; index < mapLength; index++)
                {
                    string key = CanonicalizeNext(ref reader);
                    string value = CanonicalizeNext(ref reader);
                    entries.Add(new KeyValuePair<string, string>(key, value));
                }

                entries.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));
                return "{" + string.Join(",", entries.Select(entry => entry.Key + ":" + entry.Value)) + "}";

            case MessagePackType.Array:
                int arrayLength = reader.ReadArrayHeader();
                List<string> items = new List<string>(arrayLength);
                for (int index = 0; index < arrayLength; index++)
                {
                    items.Add(CanonicalizeNext(ref reader));
                }

                return "[" + string.Join(",", items) + "]";

            case MessagePackType.Extension:
                ExtensionResult extension = reader.ReadExtensionFormat();
                return $"ext{extension.TypeCode}:{Convert.ToHexString(extension.Data.ToArray())}";

            default:
                ReadOnlySequence<byte> raw = reader.ReadRaw();
                return Convert.ToHexString(raw.ToArray());
        }
    }

    private string Canonicalize(Type declaredType, object value)
    {
        byte[] bytes = SerializeMethod.MakeGenericMethod(declaredType).Invoke(_serializer, new[] { value }) as byte[]
            ?? throw new InvalidOperationException($"The serializer returned no bytes for a value of type {declaredType.Name}.");
        MessagePackReader reader = new MessagePackReader(bytes);
        return CanonicalizeNext(ref reader);
    }
}
