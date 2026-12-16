using MessagePack;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

/// <summary>
/// A base type that carries <see cref="MessagePackObjectAttribute"/> for a fixture that breaks MessagePack's rules on purpose.
/// The MessagePack 4 source generator refuses a member without a key at compile time, and only on the type that declares the
/// attribute, while the plugin reads the attribute through inheritance and still meets the member, so the tests can check
/// that the plugin rejects it. For the same reason the analyzers do not follow the members of a type that gets the attribute
/// from here, so a member whose type has no attribute does not fail the build either.
/// </summary>
[MessagePackObject]
internal class InheritedMessagePackObject
{
}
