using System;
using MessagePack;
using MessagePack.Formatters;
using NUnit.Framework;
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

    [TerraformTypeOverride(typeof(string), typeof(TimestampValueFormatter))]
    internal struct TimestampValue
    {
        public DateTime Value { get; set; }
    }

    internal sealed class TimestampValueFormatter : IMessagePackFormatter<TimestampValue>
    {
        public TimestampValue Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            return new TimestampValue { Value = DateTime.Parse(reader.ReadString() ?? string.Empty, null, System.Globalization.DateTimeStyles.RoundtripKind) };
        }

        public void Serialize(ref MessagePackWriter writer, TimestampValue value, MessagePackSerializerOptions options)
        {
            writer.Write(value.Value.ToString("O"));
        }
    }
}
