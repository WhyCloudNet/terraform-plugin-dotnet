using System;
using System.Buffers;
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
        Assert.That(() => PlanContextFactory.Create<ReplaceTestObject>(new byte[] { 0xc1 }, ReadOnlyMemory<byte>.Empty, new DefaultDynamicValueSerializer(), new TerraformAttributeResolver()), Throws.Nothing);
    }

    [Test]
    public void GetConfigValueState_WithAnotherExtensionWithALongPayloadBeforeTheAttribute_ReadsTheAttributeAfterIt()
    {
        byte[] config = ConfigWithAnotherExtensionBeforeNullAndUnknownValues();
        PlanContext<ReplaceTestObject> context = PlanContextFactory.Create<ReplaceTestObject>(config, ReadOnlyMemory<byte>.Empty, new DefaultDynamicValueSerializer(), new TerraformAttributeResolver());

        Assert.That(
            (context.GetConfigValueState(RegionKey), context.GetConfigValueState(SizeKey), context.GetConfigValueState(IdKey)),
            Is.EqualTo((ConfigValueState.Known, ConfigValueState.Null, ConfigValueState.Unknown)));
    }

    private static byte[] ConfigWithAnotherExtensionBeforeNullAndUnknownValues()
    {
        ArrayBufferWriter<byte> buffer = new ArrayBufferWriter<byte>();
        MessagePackWriter writer = new MessagePackWriter(buffer);
        writer.WriteMapHeader(3);
        writer.Write(RegionKey);
        writer.WriteExtensionFormat(new ExtensionResult(OtherExtensionTypeCode, new byte[LongPayloadLength]));
        writer.Write(SizeKey);
        writer.WriteNil();
        writer.Write(IdKey);
        writer.WriteExtensionFormat(new ExtensionResult(UnknownTypeCode, new byte[1]));
        writer.Flush();
        return buffer.WrittenSpan.ToArray();
    }
}
