using MessagePack;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

/// <summary>
/// A base type that carries <see cref="MessagePackObjectAttribute"/> for a fixture that breaks MessagePack's rules on purpose.
/// The MessagePack 4 source generator refuses a member without a key at compile time, and only on the type that declares the
/// attribute, while the plugin reads the attribute through inheritance and still meets the member, so the tests can check
/// that the plugin rejects it.
/// </summary>
[MessagePackObject]
internal class InheritedMessagePackObject
{
}
