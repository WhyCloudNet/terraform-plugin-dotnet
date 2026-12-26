using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Google.Protobuf;
using MessagePack;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Test.Services;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// The tfplugin5 and tfplugin6 resource hosts pass the configuration of a PlanResourceChange request to the provider, in a
/// <see cref="PlanContext{T}"/>, so that it can tell an attribute the user left unset from one that has the prior value.
/// A provider that only implements the two-argument PlanAsync keeps working. Every test runs once per protocol version.
/// </summary>
[TestFixture(ProtocolVersion.Tfplugin5, Category = TestCategory.Unit)]
[TestFixture(ProtocolVersion.Tfplugin6, Category = TestCategory.Unit)]
internal class ResourceProviderHostPlanConfig_Tests
{
    private const string PriorId = "prior-id";
    private const string ConfigId = "config-id";
    private const string ConfigRegion = "eu-west";
    private const string PriorRegion = "us-east";
    private const int ConfigSize = 5;
    private const string IdKey = "id";
    private const string RegionKey = "region";
    private const string SizeKey = "size";
    private const sbyte UnknownTypeCode = 0;

    private const string ConfigJson = """
        {
          "id": null,
          "region": "eu-west"
        }
        """;

    private static readonly byte[] MalformedConfig = new byte[] { 0xc1 };

    private readonly ProtocolVersion _version;
    private readonly IDynamicValueSerializer _serializer = new DefaultDynamicValueSerializer(new MessagePackFormatterFactory[] { new WrappedValueFormatterFactory() });

    public ResourceProviderHostPlanConfig_Tests(ProtocolVersion version)
    {
        _version = version;
    }

    [Test]
    public async Task PlanResourceChange_WithAnAttributeLeftUnsetInTheConfig_GivesTheProviderANullState()
    {
        ConfigRecordingProvider provider = new ConfigRecordingProvider();

        await PlanAsync(provider, Prior(), Proposed(), ConfigBytes(ConfigValueState.Null, ConfigValueState.Known, ConfigValueState.Null));

        Assert.That(provider.IdState, Is.EqualTo(ConfigValueState.Null));
        Assert.That(provider.Config.Id, Is.Null);
    }

    [Test]
    public async Task PlanResourceChange_WithAnAttributeLeftUnsetInTheConfig_StillGivesTheProviderThePriorValueInTheProposedState()
    {
        ConfigRecordingProvider provider = new ConfigRecordingProvider();

        await PlanAsync(provider, Prior(), Proposed(), ConfigBytes(ConfigValueState.Null, ConfigValueState.Known, ConfigValueState.Null));

        Assert.That(provider.Prior.Id, Is.EqualTo(PriorId));
        Assert.That(provider.Proposed.Id, Is.EqualTo(PriorId));
    }

    [Test]
    public async Task PlanResourceChange_WithAKnownConfigValue_GivesTheProviderAKnownStateAndTheValue()
    {
        ConfigRecordingProvider provider = new ConfigRecordingProvider();

        await PlanAsync(provider, Prior(), Proposed(), ConfigBytes(ConfigValueState.Known, ConfigValueState.Known, ConfigValueState.Known));

        Assert.That(provider.IdState, Is.EqualTo(ConfigValueState.Known));
        Assert.That(provider.RegionState, Is.EqualTo(ConfigValueState.Known));
        Assert.That(provider.SizeState, Is.EqualTo(ConfigValueState.Known));
        Assert.That((provider.Config.Id, provider.Config.Region, provider.Config.Size), Is.EqualTo((ConfigId, ConfigRegion, (int?)ConfigSize)));
    }

    [Test]
    public async Task PlanResourceChange_WithAnUnknownConfigValue_GivesTheProviderAnUnknownStateAndANullValue()
    {
        ConfigRecordingProvider provider = new ConfigRecordingProvider();

        await PlanAsync(provider, Prior(), Proposed(), ConfigBytes(ConfigValueState.Unknown, ConfigValueState.Unknown, ConfigValueState.Unknown));

        Assert.That(provider.IdState, Is.EqualTo(ConfigValueState.Unknown));
        Assert.That(provider.RegionState, Is.EqualTo(ConfigValueState.Unknown));
        Assert.That(provider.SizeState, Is.EqualTo(ConfigValueState.Unknown));
        Assert.That((provider.Config.Id, provider.Config.Region, provider.Config.Size), Is.EqualTo(((string)null, (string)null, (int?)null)));
    }

    [Test]
    public async Task PlanResourceChange_WithNullKnownAndUnknownValues_GivesTheProviderEachState()
    {
        ConfigRecordingProvider provider = new ConfigRecordingProvider();

        await PlanAsync(provider, Prior(), Proposed(), ConfigBytes(ConfigValueState.Unknown, ConfigValueState.Known, ConfigValueState.Null));

        Assert.That((provider.IdState, provider.RegionState, provider.SizeState), Is.EqualTo((ConfigValueState.Unknown, ConfigValueState.Known, ConfigValueState.Null)));
    }

    [Test]
    public async Task PlanResourceChange_WithAConfigInJson_GivesTheProviderNullAndKnownStates()
    {
        ConfigRecordingProvider provider = new ConfigRecordingProvider();

        await PlanAsync(provider, Prior(), Proposed(), null, ByteString.CopyFromUtf8(ConfigJson));

        Assert.That(provider.IdState, Is.EqualTo(ConfigValueState.Null));
        Assert.That(provider.RegionState, Is.EqualTo(ConfigValueState.Known));
    }

    [Test]
    public async Task PlanResourceChange_WithAProviderThatReadsTheConfigByExpression_GivesTheProviderTheState()
    {
        ConfigRecordingProvider provider = new ConfigRecordingProvider();

        await PlanAsync(provider, Prior(), Proposed(), ConfigBytes(ConfigValueState.Unknown, ConfigValueState.Known, ConfigValueState.Null));

        Assert.That(provider.IdStateByExpression, Is.EqualTo(ConfigValueState.Unknown));
    }

    [Test]
    public async Task PlanResourceChange_WithAProviderThatOnlyImplementsTheTwoArgumentPlanAsync_CallsIt()
    {
        TwoArgumentProvider provider = new TwoArgumentProvider();

        byte[] planned = await PlanAsync(provider, Prior(), Proposed(), ConfigBytes(ConfigValueState.Null, ConfigValueState.Known, ConfigValueState.Null));

        Assert.That(provider.PlanCalls, Is.EqualTo(1));
        Assert.That(_serializer.DeserializeMsgPack<ReplaceTestObject>(planned).Region, Is.EqualTo(PriorRegion));
    }

    [Test]
    public async Task PlanResourceChange_WithAProviderThatOnlyImplementsTheTwoArgumentPlanAsyncAndAnUnreadableConfig_CallsIt()
    {
        TwoArgumentProvider provider = new TwoArgumentProvider();

        await PlanAsync(provider, Prior(), Proposed(), ByteString.CopyFrom(MalformedConfig));

        Assert.That(provider.PlanCalls, Is.EqualTo(1));
    }

    [Test]
    public async Task PlanResourceChange_WithAProviderThatOnlyImplementsTheTwoArgumentPlanAsyncAndNoConfig_CallsIt()
    {
        TwoArgumentProvider provider = new TwoArgumentProvider();

        await PlanAsync(provider, Prior(), Proposed(), null);

        Assert.That(provider.PlanCalls, Is.EqualTo(1));
    }

    [Test]
    public async Task PlanResourceChange_WithNoConfig_GivesTheProviderAContextThatCannotBeRead()
    {
        ConfigRecordingProvider provider = new ConfigRecordingProvider();

        await PlanAsync(provider, Prior(), Proposed(), null);

        Assert.That(provider.ConfigReadFailure, Is.InstanceOf<InvalidOperationException>());
    }

    private static ReplaceTestObject Prior()
    {
        return new ReplaceTestObject { Id = PriorId, Region = PriorRegion };
    }

    private static ReplaceTestObject Proposed()
    {
        return new ReplaceTestObject { Id = PriorId, Region = ConfigRegion };
    }

    private static ByteString ConfigBytes(ConfigValueState id, ConfigValueState region, ConfigValueState size)
    {
        MessagePackWriter writer = default;
        try
        {
            writer.WriteMapHeader(3);
            writer.WriteString(IdKey);
            WriteString(ref writer, id, ConfigId);
            writer.WriteString(RegionKey);
            WriteString(ref writer, region, ConfigRegion);
            writer.WriteString(SizeKey);
            switch (size)
            {
                case ConfigValueState.Null:
                    writer.WriteNil();
                    break;
                case ConfigValueState.Known:
                    writer.WriteInt32(ConfigSize);
                    break;
                default:
                    WriteUnknown(ref writer);
                    break;
            }

            return ByteString.CopyFrom(writer.ToArray());
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static void WriteString(ref MessagePackWriter writer, ConfigValueState state, string value)
    {
        switch (state)
        {
            case ConfigValueState.Null:
                writer.WriteNil();
                break;
            case ConfigValueState.Known:
                writer.WriteString(value);
                break;
            default:
                WriteUnknown(ref writer);
                break;
        }
    }

    private static void WriteUnknown(ref MessagePackWriter writer)
    {
        WriteExtension(ref writer, UnknownTypeCode, new byte[1]);
    }

    private async Task<byte[]> PlanAsync(IResourceProvider<ReplaceTestObject> provider, ReplaceTestObject prior, ReplaceTestObject proposed, ByteString configMsgpack, ByteString configJson = null)
    {
        IResourceUpgrader<ReplaceTestObject> upgrader = new DefaultResourceUpgrader<ReplaceTestObject>(_serializer, new TerraformAttributeResolver());
        ByteString priorBytes = ByteString.CopyFrom(_serializer.SerializeMsgPack(prior));
        ByteString proposedBytes = ByteString.CopyFrom(_serializer.SerializeMsgPack(proposed));

        if (_version == ProtocolVersion.Tfplugin5)
        {
            StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject> host =
                new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject>(provider, upgrader, _serializer);
            Tfplugin5.PlanResourceChange.Types.Request request = new Tfplugin5.PlanResourceChange.Types.Request
            {
                PriorState = new Tfplugin5.DynamicValue { Msgpack = priorBytes },
                ProposedNewState = new Tfplugin5.DynamicValue { Msgpack = proposedBytes },
            };
            if (configMsgpack is not null)
            {
                request.Config = new Tfplugin5.DynamicValue { Msgpack = configMsgpack };
            }
            else if (configJson is not null)
            {
                request.Config = new Tfplugin5.DynamicValue { Json = configJson };
            }

            Tfplugin5.PlanResourceChange.Types.Response response = await host.PlanResourceChange(request);
            return response.PlannedState.Msgpack.ToByteArray();
        }

        StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject> host6 =
            new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject>(provider, upgrader, _serializer);
        Tfplugin6.PlanResourceChange.Types.Request request6 = new Tfplugin6.PlanResourceChange.Types.Request
        {
            PriorState = new Tfplugin6.DynamicValue { Msgpack = priorBytes },
            ProposedNewState = new Tfplugin6.DynamicValue { Msgpack = proposedBytes },
        };
        if (configMsgpack is not null)
        {
            request6.Config = new Tfplugin6.DynamicValue { Msgpack = configMsgpack };
        }
        else if (configJson is not null)
        {
            request6.Config = new Tfplugin6.DynamicValue { Json = configJson };
        }

        Tfplugin6.PlanResourceChange.Types.Response response6 = await host6.PlanResourceChange(request6);
        return response6.PlannedState.Msgpack.ToByteArray();
    }

    /// <summary>
    /// A provider that implements the plan overload with the context and records what it sees in it.
    /// </summary>
    private static void WriteExtension(ref MessagePackWriter writer, sbyte typeCode, byte[] payload)
    {
        writer.WriteExtHeader(typeCode, payload.Length);
        writer.WriteRaw(payload);
    }

    private sealed class ConfigRecordingProvider : IResourceProvider<ReplaceTestObject>
    {
        public ReplaceTestObject Prior { get; private set; }

        public ReplaceTestObject Proposed { get; private set; }

        public ReplaceTestObject Config { get; private set; }

        public Exception ConfigReadFailure { get; private set; }

        public ConfigValueState IdState { get; private set; }

        public ConfigValueState RegionState { get; private set; }

        public ConfigValueState SizeState { get; private set; }

        public ConfigValueState IdStateByExpression { get; private set; }

        public Task<ReplaceTestObject> PlanAsync(ReplaceTestObject prior, ReplaceTestObject proposed)
        {
            throw new InvalidOperationException("The host must call the overload with the context.");
        }

        public Task<ReplaceTestObject> PlanAsync(ReplaceTestObject prior, ReplaceTestObject proposed, PlanContext<ReplaceTestObject> context)
        {
            Prior = prior;
            Proposed = proposed;
            try
            {
                Config = context.Config;
                IdState = context.GetConfigValueState(IdKey);
                RegionState = context.GetConfigValueState(RegionKey);
                SizeState = context.GetConfigValueState(SizeKey);
                IdStateByExpression = context.GetConfigValueState(resource => resource.Id);
            }
            catch (InvalidOperationException exception)
            {
                ConfigReadFailure = exception;
            }

            return Task.FromResult(proposed);
        }

        public Task<ReplaceTestObject> CreateAsync(ReplaceTestObject planned) => Task.FromResult(planned);

        public Task<ReplaceTestObject> ReadAsync(ReplaceTestObject resource) => Task.FromResult(resource);

        public Task<ReplaceTestObject> UpdateAsync(ReplaceTestObject prior, ReplaceTestObject planned) => Task.FromResult(planned);

        public Task DeleteAsync(ReplaceTestObject resource) => Task.CompletedTask;

        public Task<IList<ReplaceTestObject>> ImportAsync(string id) => Task.FromResult<IList<ReplaceTestObject>>(new List<ReplaceTestObject>());
    }

    /// <summary>
    /// A provider written before the plan context existed: it only implements the two-argument PlanAsync and plans the prior region.
    /// </summary>
    private sealed class TwoArgumentProvider : IResourceProvider<ReplaceTestObject>
    {
        public int PlanCalls { get; private set; }

        public Task<ReplaceTestObject> PlanAsync(ReplaceTestObject prior, ReplaceTestObject proposed)
        {
            PlanCalls++;
            proposed.Region = prior.Region;
            return Task.FromResult(proposed);
        }

        public Task<ReplaceTestObject> CreateAsync(ReplaceTestObject planned) => Task.FromResult(planned);

        public Task<ReplaceTestObject> ReadAsync(ReplaceTestObject resource) => Task.FromResult(resource);

        public Task<ReplaceTestObject> UpdateAsync(ReplaceTestObject prior, ReplaceTestObject planned) => Task.FromResult(planned);

        public Task DeleteAsync(ReplaceTestObject resource) => Task.CompletedTask;

        public Task<IList<ReplaceTestObject>> ImportAsync(string id) => Task.FromResult<IList<ReplaceTestObject>>(new List<ReplaceTestObject>());
    }
}
