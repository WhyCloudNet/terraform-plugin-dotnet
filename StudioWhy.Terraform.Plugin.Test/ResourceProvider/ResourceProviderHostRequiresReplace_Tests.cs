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
/// The tfplugin5 and tfplugin6 resource hosts send the attributes that require a replace in the PlanResourceChange response.
/// Every test runs once per protocol version.
/// </summary>
[TestFixture(ProtocolVersion.Tfplugin5, Category = TestCategory.Unit)]
[TestFixture(ProtocolVersion.Tfplugin6, Category = TestCategory.Unit)]
internal class ResourceProviderHostRequiresReplace_Tests
{
    private const string FirstRegion = "eu-west";
    private const string SecondRegion = "us-east";
    private const string PlannedId = "planned-id";
    private const string FirstKey = "env";
    private const string SecondKey = "tier";
    private const string FirstValue = "prod";
    private const string SecondValue = "dev";
    private const string FirstOpaqueText = "first";
    private const string FirstZoneName = "zone-a";
    private const string SecondZoneName = "zone-b";
    private const string SecondOpaqueText = "second";
    private const int FirstSize = 10;
    private const int SecondSize = 20;
    private const int FirstZone = 1;
    private const int SecondZone = 2;

    private readonly ProtocolVersion _version;
    private readonly IDynamicValueSerializer _serializer = new DefaultDynamicValueSerializer(new MessagePackFormatterFactory[] { new WrappedValueFormatterFactory() });

    public ResourceProviderHostRequiresReplace_Tests(ProtocolVersion version)
    {
        _version = version;
    }

    private static ReplaceTestObject Object(string region, int? size = null, int? zone = null)
    {
        return new ReplaceTestObject { Id = PlannedId, Region = region, Size = size, Zone = zone };
    }

    private static ReplaceTestObject ObjectWithLabels(string value)
    {
        Dictionary<string, string> labels = new() { { FirstKey, value }, { SecondKey, value } };
        return new ReplaceTestObject { Id = PlannedId, Region = FirstRegion, Labels = new WrappedValue<Dictionary<string, string>>(labels) };
    }

    [Test]
    public async Task PlanResourceChange_WhenAMarkedAttributeChanges_SendsItsPathInRequiresReplace()
    {
        PlanResult result = await PlanAsync(Object(FirstRegion), Object(SecondRegion));

        Assert.That(result.RequiresReplace, Is.EqualTo(new[] { new[] { ReplaceTestObject.RegionKey } }));
    }

    [Test]
    public async Task PlanResourceChange_WhenSeveralMarkedAttributesChange_SendsAPathForEachInOrder()
    {
        PlanResult result = await PlanAsync(Object(FirstRegion, zone: FirstZone), Object(SecondRegion, zone: SecondZone));

        Assert.That(
            result.RequiresReplace,
            Is.EqualTo(new[] { new[] { ReplaceTestObject.RegionKey }, new[] { ReplaceTestObject.ZoneKey } }));
    }

    [Test]
    public async Task PlanResourceChange_WhenOnlyAnUnmarkedAttributeChanges_SendsNoRequiresReplace()
    {
        PlanResult result = await PlanAsync(Object(FirstRegion, FirstSize), Object(FirstRegion, SecondSize));

        Assert.That(result.RequiresReplace, Is.Empty);
    }

    [Test]
    public async Task PlanResourceChange_WhenNothingChanges_SendsNoRequiresReplace()
    {
        PlanResult result = await PlanAsync(Object(FirstRegion, FirstSize), Object(FirstRegion, FirstSize));

        Assert.That(result.RequiresReplace, Is.Empty);
    }

    [Test]
    public async Task PlanResourceChange_ForANewResource_SendsNoRequiresReplace()
    {
        PlanResult result = await PlanAsync(null, Object(SecondRegion));

        Assert.That(result.RequiresReplace, Is.Empty);
    }

    [Test]
    public async Task PlanResourceChange_WhenAWrappedMapHasTheSameContentAfterBeingDecodedAgain_SendsNoRequiresReplace()
    {
        PlanResult result = await PlanAsync(ObjectWithLabels(FirstValue), ObjectWithLabels(FirstValue));

        Assert.That(result.RequiresReplace, Is.Empty);
    }

    [Test]
    public async Task PlanResourceChange_WhenAValueOfAWrappedMapChanges_SendsItsPathInRequiresReplace()
    {
        PlanResult result = await PlanAsync(ObjectWithLabels(FirstValue), ObjectWithLabels(SecondValue));

        Assert.That(result.RequiresReplace, Is.EqualTo(new[] { new[] { ReplaceTestObject.LabelsKey } }));
    }

    [Test]
    public async Task PlanResourceChange_WhenATypeWithoutATypeLevelFormatterChanges_SendsItsPathInRequiresReplace()
    {
        ReplaceTestObject prior = new() { Id = PlannedId, Region = FirstRegion, Opaque = new OpaqueValue(FirstOpaqueText) };
        ReplaceTestObject proposed = new() { Id = PlannedId, Region = FirstRegion, Opaque = new OpaqueValue(SecondOpaqueText) };

        PlanResult result = await PlanAsync(prior, proposed);

        Assert.That(result.RequiresReplace, Is.EqualTo(new[] { new[] { ReplaceTestObject.OpaqueKey } }));
    }

    [Test]
    public async Task PlanResourceChange_WhenASetHasTheSameElementsInAnotherOrder_SendsNoRequiresReplace()
    {
        ReplaceTestObject prior = new() { Id = PlannedId, Region = FirstRegion, Zones = new HashSet<string> { FirstZoneName, SecondZoneName } };
        ReplaceTestObject proposed = new() { Id = PlannedId, Region = FirstRegion, Zones = new HashSet<string> { SecondZoneName, FirstZoneName } };

        PlanResult result = await PlanAsync(prior, proposed);

        Assert.That(result.RequiresReplace, Is.Empty);
    }

    [Test]
    public async Task PlanResourceChange_WhenAMarkedAttributeChanges_StillReturnsThePlannedState()
    {
        PlanResult result = await PlanAsync(Object(FirstRegion), Object(SecondRegion));

        Assert.That((result.Planned.Id, result.Planned.Region), Is.EqualTo((PlannedId, SecondRegion)));
    }

    private async Task<PlanResult> PlanAsync(ReplaceTestObject prior, ReplaceTestObject proposed)
    {
        PlanningProvider provider = new PlanningProvider();
        DefaultResourceUpgrader<ReplaceTestObject> upgrader = new DefaultResourceUpgrader<ReplaceTestObject>(_serializer, new TerraformAttributeResolver());
        ByteString priorBytes = Encode(prior);
        ByteString proposedBytes = Encode(proposed);

        if (_version == ProtocolVersion.Tfplugin5)
        {
            StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject> host =
                new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin5.ResourceProviderHost<ReplaceTestObject>(provider, upgrader, _serializer);
            Tfplugin5.PlanResourceChange.Types.Response response = await host.PlanResourceChange(new Tfplugin5.PlanResourceChange.Types.Request
            {
                PriorState = new Tfplugin5.DynamicValue { Msgpack = priorBytes },
                ProposedNewState = new Tfplugin5.DynamicValue { Msgpack = proposedBytes },
            });
            return new PlanResult(
                Decode(response.PlannedState.Msgpack),
                response.RequiresReplace.Select(path => path.Steps.Select(step => step.AttributeName).ToArray()).ToArray());
        }

        StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject> host6 =
            new StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<ReplaceTestObject>(provider, upgrader, _serializer);
        Tfplugin6.PlanResourceChange.Types.Response response6 = await host6.PlanResourceChange(new Tfplugin6.PlanResourceChange.Types.Request
        {
            PriorState = new Tfplugin6.DynamicValue { Msgpack = priorBytes },
            ProposedNewState = new Tfplugin6.DynamicValue { Msgpack = proposedBytes },
        });
        return new PlanResult(
            Decode(response6.PlannedState.Msgpack),
            response6.RequiresReplace.Select(path => path.Steps.Select(step => step.AttributeName).ToArray()).ToArray());
    }

    private ByteString Encode(ReplaceTestObject value)
    {
        // A missing object is MessagePack nil, as Terraform sends for the prior state of a create.
        return ByteString.CopyFrom(_serializer.SerializeMsgPack(value));
    }

    private ReplaceTestObject Decode(ByteString bytes)
    {
        return _serializer.DeserializeMsgPack<ReplaceTestObject>(bytes.Memory);
    }

    private sealed record PlanResult(ReplaceTestObject Planned, IReadOnlyList<string[]> RequiresReplace);

    /// <summary>
    /// Plans exactly what Terraform proposed, as a provider that has nothing to compute does.
    /// </summary>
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
