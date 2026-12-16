using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.Test.Serialization;

/// <summary>
/// One computed string, as a resource declares it, for the tests of <see cref="ComputedStringValueFormatter"/>. The integer
/// key writes the object as an array of one element, so its bytes are 0x91 followed by the bytes of the value.
/// </summary>
[MessagePackObject]
internal class ComputedStringHolder
{
    [Key(0)]
    [Computed(typeof(ComputedStringValueFormatter))]
    public string Value { get; set; }
}
