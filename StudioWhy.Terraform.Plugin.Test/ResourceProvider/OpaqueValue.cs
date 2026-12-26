using MessagePack;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// A value type with no type-level MessagePack formatter. A property of this type can only be written through a
/// property-level <see cref="MessagePackFormatterAttribute"/>, so it cannot be serialized on its own by its declared type.
/// It is equal by value, as a record.
/// </summary>
/// <param name="Text">The text the value holds.</param>
public sealed record OpaqueValue(string Text);
