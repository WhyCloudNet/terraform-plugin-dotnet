using System;
using System.Collections.Generic;
using MessagePack;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

[TestFixture(TestOf = typeof(PlanContext<>), Category = TestCategory.Unit)]
internal class PlanContext_Tests
{
    private const string IdKey = "id";
    private const string RegionKey = "region";
    private const string SizeKey = "size";
    private const string ZoneKey = "zone";
    private const string RegionValue = "eu-west";
    private const sbyte OtherExtensionTypeCode = 1;
    private const sbyte UnknownTypeCode = 0;
    private const int LongPayloadLength = 9;

    private static readonly IReadOnlyDictionary<string, ConfigValueState> States = new Dictionary<string, ConfigValueState>
    {
        { IdKey, ConfigValueState.Unknown },
        { RegionKey, ConfigValueState.Known },
        { SizeKey, ConfigValueState.Null },
    };

    [Test]
    public void GetConfigValueState_ForAnAttributeName_ReturnsItsState()
    {
        PlanContext<ReplaceTestObject> context = new PlanContext<ReplaceTestObject>(new ReplaceTestObject(), States);

        Assert.That(
            (context.GetConfigValueState(IdKey), context.GetConfigValueState(RegionKey), context.GetConfigValueState(SizeKey)),
            Is.EqualTo((ConfigValueState.Unknown, ConfigValueState.Known, ConfigValueState.Null)));
    }

    [Test]
    public void GetConfigValueState_ForAProperty_ReturnsTheStateOfItsAttribute()
    {
        PlanContext<ReplaceTestObject> context = new PlanContext<ReplaceTestObject>(new ReplaceTestObject(), States);

        Assert.That(context.GetConfigValueState(resource => resource.Id), Is.EqualTo(ConfigValueState.Unknown));
        Assert.That(context.GetConfigValueState(resource => resource.Size), Is.EqualTo(ConfigValueState.Null));
    }

    [Test]
    public void GetConfigValueState_ForAPropertyConvertedToObject_ReturnsTheStateOfItsAttribute()
    {
        PlanContext<ReplaceTestObject> context = new PlanContext<ReplaceTestObject>(new ReplaceTestObject(), States);

        Assert.That(context.GetConfigValueState<object>(resource => resource.Region), Is.EqualTo(ConfigValueState.Known));
    }

    [Test]
    public void GetConfigValueState_ForAnAttributeTheConfigurationDoesNotMention_ReturnsNull()
    {
        PlanContext<ReplaceTestObject> context = new PlanContext<ReplaceTestObject>(new ReplaceTestObject(), States);

        Assert.That(context.GetConfigValueState(ZoneKey), Is.EqualTo(ConfigValueState.Null));
    }

    [Test]
    public void GetConfigValueState_ForANameThatIsNotAnAttribute_Throws()
    {
        PlanContext<ReplaceTestObject> context = new PlanContext<ReplaceTestObject>(new ReplaceTestObject(), States);

        Assert.That(() => context.GetConfigValueState("no-such-attribute"), Throws.ArgumentException);
    }

    [Test]
    public void GetConfigValueState_ForAnExpressionThatIsNotAProperty_Throws()
    {
        PlanContext<ReplaceTestObject> context = new PlanContext<ReplaceTestObject>(new ReplaceTestObject(), States);

        Assert.That(() => context.GetConfigValueState(resource => resource.Region.Length), Throws.ArgumentException);
    }

    [Test]
    public void Config_ForAContextMadeFromValues_ReturnsTheConfig()
    {
        ReplaceTestObject config = new ReplaceTestObject { Region = RegionValue };
        PlanContext<ReplaceTestObject> context = new PlanContext<ReplaceTestObject>(config, States);

        Assert.That(context.Config, Is.SameAs(config));
    }

    [Test]
    public void Create_WithAnUnreadableConfigThatIsNotUsed_DoesNotThrow()
    {
        Assert.That(() => PlanContextFactory.Create<ReplaceTestObject>(new byte[] { 0xc1 }, ReadOnlyMemory<byte>.Empty, new DefaultDynamicValueSerializer(new MessagePackFormatterFactory[] { new WrappedValueFormatterFactory() }), new TerraformAttributeResolver()), Throws.Nothing);
    }

    [Test]
    public void GetConfigValueState_WithAnotherExtensionWithALongPayloadBeforeTheAttribute_ReadsTheAttributeAfterIt()
    {
        byte[] config = ConfigWithAnotherExtensionBeforeNullAndUnknownValues();
        PlanContext<ReplaceTestObject> context = PlanContextFactory.Create<ReplaceTestObject>(config, ReadOnlyMemory<byte>.Empty, new DefaultDynamicValueSerializer(new MessagePackFormatterFactory[] { new WrappedValueFormatterFactory() }), new TerraformAttributeResolver());

        Assert.That(
            (context.GetConfigValueState(RegionKey), context.GetConfigValueState(SizeKey), context.GetConfigValueState(IdKey)),
            Is.EqualTo((ConfigValueState.Known, ConfigValueState.Null, ConfigValueState.Unknown)));
    }

    private static byte[] ConfigWithAnotherExtensionBeforeNullAndUnknownValues()
    {
        MessagePackWriter writer = default;
        try
        {
            writer.WriteMapHeader(3);
            writer.WriteString(RegionKey);
            WriteExtension(ref writer, OtherExtensionTypeCode, new byte[LongPayloadLength]);
            writer.WriteString(SizeKey);
            writer.WriteNil();
            writer.WriteString(IdKey);
            WriteExtension(ref writer, UnknownTypeCode, new byte[1]);
            return writer.ToArray();
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static void WriteExtension(ref MessagePackWriter writer, sbyte typeCode, byte[] payload)
    {
        writer.WriteExtHeader(typeCode, payload.Length);
        writer.WriteRaw(payload);
    }
}
