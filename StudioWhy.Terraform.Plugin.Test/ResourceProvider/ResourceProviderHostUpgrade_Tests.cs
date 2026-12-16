using System.Collections.Generic;
using System.Linq;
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
/// The tfplugin5 and tfplugin6 resource hosts never return an unknown value in a state that Terraform stores: the responses to
/// UpgradeResourceState, ReadResource, ImportResourceState and ApplyResourceChange. Terraform 1.9.8 rejects one, and after an
/// apply every value must be known. A computed value that is null stays null. A plan still plans it as unknown.
/// Every test runs once per protocol version.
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
    private const string ImportId = "import-id";
    private const int ImportedCount = 2;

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
    private readonly IDynamicValueSerializer _serializer = new DefaultDynamicValueSerializer(new MessagePackFormatterFactory[] { new WrappedValueFormatterFactory() });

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

        Assert.That(UnknownValueRemover.ContainsUnknown(upgraded), Is.False);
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
    public async Task ReadResource_WhenTheProviderReadsANullComputedValue_ReturnsItAsNull()
    {
        byte[] state = await ReadAsync(new ReplaceTestObject { Id = StoredId, Region = StoredRegion });

        Assert.That(MessagePackTypeOf(state, IdKey), Is.EqualTo(MessagePackType.Nil));
        Assert.That(UnknownValueRemover.ContainsUnknown(state), Is.False);
    }

    [Test]
    public async Task ReadResource_WhenTheProviderReadsAComputedValue_KeepsIt()
    {
        byte[] state = await ReadAsync(new ReplaceTestObject { Id = StoredId, Region = StoredRegion }, new PlanningProvider());

        Assert.That(_serializer.DeserializeMsgPack<ReplaceTestObject>(state).Id, Is.EqualTo(StoredId));
    }

    [Test]
    public async Task ImportResourceState_WhenTheProviderImportsNullComputedValues_ReturnsThemAsNullForEachResource()
    {
        IReadOnlyList<byte[]> states = await ImportAsync();

        Assert.That(states, Has.Count.EqualTo(ImportedCount));
        Assert.That(states.Select(state => MessagePackTypeOf(state, IdKey)), Is.All.EqualTo(MessagePackType.Nil));
    }

    [Test]
    public async Task ApplyResourceChange_WhenACreateLeavesAComputedValueNull_ReturnsItAsNull()
    {
        byte[] state = await ApplyAsync(null, new ReplaceTestObject { Region = StoredRegion });

        Assert.That(MessagePackTypeOf(state, IdKey), Is.EqualTo(MessagePackType.Nil));
    }

    [Test]
    public async Task ApplyResourceChange_WhenAnUpdateLeavesAComputedValueNull_ReturnsItAsNull()
    {
        byte[] state = await ApplyAsync(new ReplaceTestObject { Id = StoredId, Region = StoredRegion }, new ReplaceTestObject { Region = StoredRegion });

        Assert.That(MessagePackTypeOf(state, IdKey), Is.EqualTo(MessagePackType.Nil));
    }

    [Test]
    public async Task ApplyResourceChange_WhenACreateFillsAComputedValue_KeepsIt()
    {
        byte[] state = await ApplyAsync(null, new ReplaceTestObject { Id = StoredId, Region = StoredRegion }, new PlanningProvider());

        Assert.That(_serializer.DeserializeMsgPack<ReplaceTestObject>(state).Id, Is.EqualTo(StoredId));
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

    private static IResourceUpgrader<ReplaceTestObject> DefaultUpgrader()
    {
        return new DefaultResourceUpgrader<ReplaceTestObject>(new DefaultDynamicValueSerializer(new MessagePackFormatterFactory[] { new WrappedValueFormatterFactory() }), new TerraformAttributeResolver());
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

    private async Task<byte[]> ReadAsync(ReplaceTestObject current, IResourceProvider<ReplaceTestObject> provider = null)
    {
        IResourceProvider<ReplaceTestObject> reader = provider ?? new NullComputedProvider();
        IResourceUpgrader<ReplaceTestObject> upgrader = DefaultUpgrader();
        ByteString currentBytes = ByteString.CopyFrom(_serializer.SerializeMsgPack(current));

        if (_version == ProtocolVersion.Tfplugin5)
        {
            StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject> host =
                new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject>(reader, upgrader, _serializer);
            Tfplugin5.ReadResource.Types.Response response = await host.ReadResource(new Tfplugin5.ReadResource.Types.Request
            {
                CurrentState = new Tfplugin5.DynamicValue { Msgpack = currentBytes },
            });
            return response.NewState.Msgpack.ToByteArray();
        }

        StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject> host6 =
            new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject>(reader, upgrader, _serializer);
        Tfplugin6.ReadResource.Types.Response response6 = await host6.ReadResource(new Tfplugin6.ReadResource.Types.Request
        {
            CurrentState = new Tfplugin6.DynamicValue { Msgpack = currentBytes },
        });
        return response6.NewState.Msgpack.ToByteArray();
    }

    private async Task<IReadOnlyList<byte[]>> ImportAsync()
    {
        NullComputedProvider provider = new NullComputedProvider();
        IResourceUpgrader<ReplaceTestObject> upgrader = DefaultUpgrader();

        if (_version == ProtocolVersion.Tfplugin5)
        {
            StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject> host =
                new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject>(provider, upgrader, _serializer);
            Tfplugin5.ImportResourceState.Types.Response response = await host.ImportResourceState(new Tfplugin5.ImportResourceState.Types.Request { Id = ImportId });
            return response.ImportedResources.Select(resource => resource.State.Msgpack.ToByteArray()).ToArray();
        }

        StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject> host6 =
            new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject>(provider, upgrader, _serializer);
        Tfplugin6.ImportResourceState.Types.Response response6 = await host6.ImportResourceState(new Tfplugin6.ImportResourceState.Types.Request { Id = ImportId });
        return response6.ImportedResources.Select(resource => resource.State.Msgpack.ToByteArray()).ToArray();
    }

    private async Task<byte[]> ApplyAsync(ReplaceTestObject prior, ReplaceTestObject planned, IResourceProvider<ReplaceTestObject> provider = null)
    {
        IResourceProvider<ReplaceTestObject> applier = provider ?? new NullComputedProvider();
        IResourceUpgrader<ReplaceTestObject> upgrader = DefaultUpgrader();
        ByteString priorBytes = ByteString.CopyFrom(_serializer.SerializeMsgPack(prior));
        ByteString plannedBytes = ByteString.CopyFrom(_serializer.SerializeMsgPack(planned));

        if (_version == ProtocolVersion.Tfplugin5)
        {
            StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject> host =
                new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject>(applier, upgrader, _serializer);
            Tfplugin5.ApplyResourceChange.Types.Response response = await host.ApplyResourceChange(new Tfplugin5.ApplyResourceChange.Types.Request
            {
                PriorState = new Tfplugin5.DynamicValue { Msgpack = priorBytes },
                PlannedState = new Tfplugin5.DynamicValue { Msgpack = plannedBytes },
            });
            return response.NewState.Msgpack.ToByteArray();
        }

        StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject> host6 =
            new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject>(applier, upgrader, _serializer);
        Tfplugin6.ApplyResourceChange.Types.Response response6 = await host6.ApplyResourceChange(new Tfplugin6.ApplyResourceChange.Types.Request
        {
            PriorState = new Tfplugin6.DynamicValue { Msgpack = priorBytes },
            PlannedState = new Tfplugin6.DynamicValue { Msgpack = plannedBytes },
        });
        return response6.NewState.Msgpack.ToByteArray();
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

    /// <summary>
    /// A provider that never computes the id: what it reads, imports, creates or updates has a null id.
    /// </summary>
    private sealed class NullComputedProvider : IResourceProvider<ReplaceTestObject>
    {
        public Task<ReplaceTestObject> PlanAsync(ReplaceTestObject prior, ReplaceTestObject proposed) => Task.FromResult(proposed);

        public Task<ReplaceTestObject> CreateAsync(ReplaceTestObject planned) => Task.FromResult(WithoutId(planned));

        public Task<ReplaceTestObject> ReadAsync(ReplaceTestObject resource) => Task.FromResult(WithoutId(resource));

        public Task<ReplaceTestObject> UpdateAsync(ReplaceTestObject prior, ReplaceTestObject planned) => Task.FromResult(WithoutId(planned));

        public Task DeleteAsync(ReplaceTestObject resource) => Task.CompletedTask;

        public Task<IList<ReplaceTestObject>> ImportAsync(string id)
        {
            IList<ReplaceTestObject> imported = Enumerable.Range(0, ImportedCount).Select(index => new ReplaceTestObject { Region = StoredRegion }).ToList();
            return Task.FromResult(imported);
        }

        private static ReplaceTestObject WithoutId(ReplaceTestObject resource)
        {
            return new ReplaceTestObject { Region = resource.Region };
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
