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
/// The tfplugin5 and tfplugin6 resource hosts never return an unknown value in UpgradeResourceState, because Terraform 1.9.8
/// rejects one. A computed value that is null stays null. Every test runs once per protocol version.
/// </summary>
[TestFixture(ProtocolVersion.Tfplugin5, Category = TestCategory.Unit)]
[TestFixture(ProtocolVersion.Tfplugin6, Category = TestCategory.Unit)]
internal class ResourceProviderHostUpgrade_Tests
{
    private const string StoredId = "stored-id";
    private const string StoredRegion = "eu-west";
    private const string IdKey = "id";
    private const long OldSchemaVersion = 0;
    private const long CurrentSchemaVersion = 1;

    private const string StateWithoutId = """
        {
          "id": null,
          "region": "eu-west"
        }
        """;

    private const string StateWithId = """
        {
          "id": "stored-id",
          "region": "eu-west"
        }
        """;

    private readonly ProtocolVersion _version;
    private readonly IDynamicValueSerializer _serializer = new DefaultDynamicValueSerializer();

    public ResourceProviderHostUpgrade_Tests(ProtocolVersion version)
    {
        _version = version;
    }

    [Test]
    public async Task UpgradeResourceState_WithANullComputedValue_ReturnsItAsNull()
    {
        byte[] upgraded = await UpgradeAsync(OldSchemaVersion, StateWithoutId, DefaultUpgrader());

        Assert.That(MessagePackTypeOf(upgraded, IdKey), Is.EqualTo(MessagePackType.Nil));
    }

    [Test]
    public async Task UpgradeResourceState_WithANullComputedValue_ReturnsNoUnknownValue()
    {
        byte[] upgraded = await UpgradeAsync(CurrentSchemaVersion, StateWithoutId, DefaultUpgrader());

        Assert.That(ContainsUnknown(upgraded), Is.False);
    }

    [Test]
    public async Task UpgradeResourceState_WithAComputedValue_KeepsIt()
    {
        byte[] upgraded = await UpgradeAsync(OldSchemaVersion, StateWithId, DefaultUpgrader());

        ReplaceTestObject state = _serializer.DeserializeMsgPack<ReplaceTestObject>(upgraded);
        Assert.That((state.Id, state.Region), Is.EqualTo((StoredId, StoredRegion)));
    }

    [Test]
    public async Task UpgradeResourceState_WithACustomUpgraderThatLeavesAComputedValueNull_ReturnsItAsNull()
    {
        byte[] upgraded = await UpgradeAsync(OldSchemaVersion, StateWithId, new NullIdUpgrader());

        Assert.That(MessagePackTypeOf(upgraded, IdKey), Is.EqualTo(MessagePackType.Nil));
    }

    [Test]
    public async Task PlanResourceChange_WithANullComputedValue_StillPlansItAsUnknown()
    {
        byte[] planned = await PlanAsync(new ReplaceTestObject { Region = StoredRegion });

        Assert.That(MessagePackTypeOf(planned, IdKey), Is.EqualTo(MessagePackType.Extension));
    }

    private static MessagePackType MessagePackTypeOf(byte[] state, string key)
    {
        MessagePackReader reader = new MessagePackReader(state);
        int length = reader.ReadMapHeader();
        for (int index = 0; index < length; index++)
        {
            string name = reader.ReadString();
            if (name == key)
            {
                return reader.NextMessagePackType;
            }

            reader.Skip();
        }

        throw new AssertionException($"The state has no value named {key}.");
    }

    private static bool ContainsUnknown(byte[] state)
    {
        MessagePackReader reader = new MessagePackReader(state);
        return ContainsUnknown(ref reader);
    }

    private static bool ContainsUnknown(ref MessagePackReader reader)
    {
        switch (reader.NextMessagePackType)
        {
            case MessagePackType.Extension:
                return true;
            case MessagePackType.Map:
                int mapLength = reader.ReadMapHeader();
                bool mapHasUnknown = false;
                for (int index = 0; index < mapLength * 2; index++)
                {
                    mapHasUnknown |= ContainsUnknown(ref reader);
                }

                return mapHasUnknown;
            case MessagePackType.Array:
                int arrayLength = reader.ReadArrayHeader();
                bool arrayHasUnknown = false;
                for (int index = 0; index < arrayLength; index++)
                {
                    arrayHasUnknown |= ContainsUnknown(ref reader);
                }

                return arrayHasUnknown;
            default:
                reader.Skip();
                return false;
        }
    }

    private static IResourceUpgrader<ReplaceTestObject> DefaultUpgrader()
    {
        return new DefaultResourceUpgrader<ReplaceTestObject>(new DefaultDynamicValueSerializer(), new TerraformAttributeResolver());
    }

    private async Task<byte[]> UpgradeAsync(long version, string stateJson, IResourceUpgrader<ReplaceTestObject> upgrader)
    {
        PlanningProvider provider = new PlanningProvider();
        ByteString json = ByteString.CopyFromUtf8(stateJson);

        if (_version == ProtocolVersion.Tfplugin5)
        {
            StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject> host =
                new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject>(provider, upgrader, _serializer);
            Tfplugin5.UpgradeResourceState.Types.Response response = await host.UpgradeResourceState(new Tfplugin5.UpgradeResourceState.Types.Request
            {
                Version = version,
                RawState = new Tfplugin5.RawState { Json = json },
            });
            return response.UpgradedState.Msgpack.ToByteArray();
        }

        StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject> host6 =
            new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject>(provider, upgrader, _serializer);
        Tfplugin6.UpgradeResourceState.Types.Response response6 = await host6.UpgradeResourceState(new Tfplugin6.UpgradeResourceState.Types.Request
        {
            Version = version,
            RawState = new Tfplugin6.RawState { Json = json },
        });
        return response6.UpgradedState.Msgpack.ToByteArray();
    }

    private async Task<byte[]> PlanAsync(ReplaceTestObject proposed)
    {
        PlanningProvider provider = new PlanningProvider();
        IResourceUpgrader<ReplaceTestObject> upgrader = DefaultUpgrader();
        ByteString proposedBytes = ByteString.CopyFrom(_serializer.SerializeMsgPack(proposed));
        ByteString priorBytes = ByteString.CopyFrom(_serializer.SerializeMsgPack<ReplaceTestObject>(null));

        if (_version == ProtocolVersion.Tfplugin5)
        {
            StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject> host =
                new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject>(provider, upgrader, _serializer);
            Tfplugin5.PlanResourceChange.Types.Response response = await host.PlanResourceChange(new Tfplugin5.PlanResourceChange.Types.Request
            {
                PriorState = new Tfplugin5.DynamicValue { Msgpack = priorBytes },
                ProposedNewState = new Tfplugin5.DynamicValue { Msgpack = proposedBytes },
            });
            return response.PlannedState.Msgpack.ToByteArray();
        }

        StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject> host6 =
            new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject>(provider, upgrader, _serializer);
        Tfplugin6.PlanResourceChange.Types.Response response6 = await host6.PlanResourceChange(new Tfplugin6.PlanResourceChange.Types.Request
        {
            PriorState = new Tfplugin6.DynamicValue { Msgpack = priorBytes },
            ProposedNewState = new Tfplugin6.DynamicValue { Msgpack = proposedBytes },
        });
        return response6.PlannedState.Msgpack.ToByteArray();
    }

    /// <summary>
    /// An upgrader like the installer's: it builds the upgraded state itself and leaves the computed value null.
    /// </summary>
    private sealed class NullIdUpgrader : IResourceUpgrader<ReplaceTestObject>
    {
        public Task<ReplaceTestObject> UpgradeResourceStateAsync(long schemaVersion, System.ReadOnlyMemory<byte> json)
        {
            return Task.FromResult(new ReplaceTestObject { Region = StoredRegion });
        }
    }

    private sealed class PlanningProvider : IResourceProvider<ReplaceTestObject>
    {
        public Task<ReplaceTestObject> PlanAsync(ReplaceTestObject prior, ReplaceTestObject proposed) => Task.FromResult(proposed);

        public Task<ReplaceTestObject> CreateAsync(ReplaceTestObject planned) => Task.FromResult(planned);

        public Task<ReplaceTestObject> ReadAsync(ReplaceTestObject resource) => Task.FromResult(resource);

        public Task<ReplaceTestObject> UpdateAsync(ReplaceTestObject prior, ReplaceTestObject planned) => Task.FromResult(planned);

        public Task DeleteAsync(ReplaceTestObject resource) => Task.CompletedTask;

        public Task<IList<ReplaceTestObject>> ImportAsync(string id) => Task.FromResult<IList<ReplaceTestObject>>(new List<ReplaceTestObject>());
    }
}
