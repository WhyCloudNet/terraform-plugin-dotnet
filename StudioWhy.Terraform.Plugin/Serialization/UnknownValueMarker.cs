namespace StudioWhy.Terraform.Plugin.Serialization;

/// <summary>
/// How Terraform marks a value that is not known yet: a MessagePack extension of this type code. The formatter that writes
/// a computed string and the code that reads or removes unknown values in a payload all use it.
/// </summary>
internal static class UnknownValueMarker
{
    /// <summary>
    /// The type code of the MessagePack extension that stands for an unknown value.
    /// </summary>
    public const sbyte ExtensionTypeCode = 0;
}
