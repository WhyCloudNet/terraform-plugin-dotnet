using MessagePack;

namespace StudioWhy.Terraform.Plugin.Serialization;

/// <summary>
/// Serves <see cref="ComputedStringValueFormatter{TWriteBuffer, TReadBuffer}"/> for <see cref="string"/>, so that
/// <c>[Computed(typeof(ComputedStringValueFormatter))]</c> and <c>[MessagePackFormatter(typeof(ComputedStringValueFormatter))]</c>
/// name it without its buffer type parameters. The MessagePack source generator adds the overload that takes the buffer types.
/// Name it on a member only: in a resolver chain it would serve every string, its own inner string formatter included.
/// </summary>
public sealed partial class ComputedStringValueFormatter : MessagePackFormatterFactory
{
    public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
    {
        if (type == typeof(string))
        {
            return new ComputedStringValueFormatter<TWriteBuffer, TReadBuffer>();
        }

        return null;
    }
}
