using System;
using MessagePack;
using NUnit.Framework;
using SerializerFoundation;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Types;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Schemas.Types;

/// <summary>
/// The type override is read by the tfplugin6 type builder only.
/// </summary>
[TestFixture]
[Category(TestCategory.Unit)]
internal class Tfplugin6TerraformTypeBuilder_Tests
{
    [Test]
    public void GetTerraformType_ForATypeWithATypeOverride_ReturnsTheOverrideType()
    {
        StudioWhy.Terraform.Plugin.Schemas.Types.Tfplugin6.TerraformTypeBuilder typeBuilder = new();

        TerraformType type = typeBuilder.GetTerraformType(typeof(TimestampValue));

        Assert.That(type, Is.EqualTo(new TerraformType.TfString()));
    }

    [Test]
    public void GetTerraformType_ForANullableTypeWithATypeOverride_ReturnsTheOverrideType()
    {
        StudioWhy.Terraform.Plugin.Schemas.Types.Tfplugin6.TerraformTypeBuilder typeBuilder = new();

        TerraformType type = typeBuilder.GetTerraformType(typeof(TimestampValue?));

        Assert.That(type, Is.EqualTo(new TerraformType.TfString()));
    }

    // Characterizes today's behavior, not the intended contract: the tfplugin5 builder does not read the override.
    [Test]
    public void GetTerraformType_ForATypeWithATypeOverride_Tfplugin5ThrowsBecauseItIgnoresTheOverride()
    {
        StudioWhy.Terraform.Plugin.Schemas.Tfplugin5.TerraformTypeBuilder typeBuilder = new();

        Assert.Throws<InvalidOperationException>(() => typeBuilder.GetTerraformType(typeof(TimestampValue)));
    }

    [TerraformTypeOverride(typeof(TimestampValueFormatter<,>), TerraformType = typeof(string))]
    internal struct TimestampValue
    {
        public DateTime Value { get; set; }
    }

    internal sealed class TimestampValueFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, TimestampValue>
        where TWriteBuffer : struct, IWriteBuffer, allows ref struct
        where TReadBuffer : struct, IReadBuffer, allows ref struct
    {
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, string> _stringFormatter;

        public void Initialize(MessagePackFormatterResolver resolver)
        {
            _stringFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string>();
        }

        public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref TimestampValue value)
        {
            string text = null;
            _stringFormatter.Deserialize(ref buffer, ref state, ref text);
            value = new TimestampValue { Value = DateTime.Parse(text ?? string.Empty, null, System.Globalization.DateTimeStyles.RoundtripKind) };
        }

        public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, TimestampValue value)
        {
            _stringFormatter.Serialize(ref buffer, ref state, value.Value.ToString("O"));
        }
    }
}
