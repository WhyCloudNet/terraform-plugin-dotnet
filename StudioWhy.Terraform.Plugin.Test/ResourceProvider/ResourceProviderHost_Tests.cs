using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Test.Services;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// The resource host of tfplugin5 and tfplugin6, called without the gRPC service. The service tests cover the happy path of every RPC. These cover how the host reads a dynamic value, and the cases around it.
/// </summary>
[TestFixture(ProtocolVersion.Tfplugin5, Category = TestCategory.Unit)]
[TestFixture(ProtocolVersion.Tfplugin6, Category = TestCategory.Unit)]
internal class ResourceProviderHost_Tests
{
    private const string EitherPayloadMessage = "Either MessagePack or Json must be non-empty.";
    private const string JsonName = "from json";
    private const string ResourceJson = """
        {
          "id": "json-id",
          "name": "from json"
        }
        """;

    private const string FirstImportedId = "first";
    private const string SecondImportedId = "second";
    private const string RequestedImportId = "requested-id";

    private readonly ProtocolVersion _version;
    private FakeProviderBackend _backend;
    private IHostHarness _host;

    public ResourceProviderHost_Tests(ProtocolVersion version)
    {
        _version = version;
    }

    [SetUp]
    public void SetUp()
    {
        _backend = new FakeProviderBackend();
        _host = _version == ProtocolVersion.Tfplugin5 ? new Tfplugin5HostHarness(_backend) : new Tfplugin6HostHarness(_backend);
    }

    [Test]
    public async Task ReadResource_WithAMessagePackState_ReturnsTheStateTheProviderRead()
    {
        ProtocolTestObject current = new ProtocolTestObject { Id = ProtocolTestData.GeneratedId, Name = ProtocolTestData.PriorName };

        ProtocolTestObject read = await _host.ReadResourceAsync(WirePayload.OfMsgpack(current));

        Assert.That((read.Id, read.Name), Is.EqualTo((ProtocolTestData.GeneratedId, ProtocolTestData.PriorName)));
    }

    [Test]
    public async Task ReadResource_WithAJsonState_ReadsTheStateFromTheJson()
    {
        ProtocolTestObject read = await _host.ReadResourceAsync(WirePayload.OfJson(ResourceJson));

        Assert.That((read.Id, read.Name), Is.EqualTo(("json-id", JsonName)));
    }

    [Test]
    public void ReadResource_WithAnEmptyState_ThrowsAnArgumentException()
    {
        ArgumentException exception = Assert.ThrowsAsync<ArgumentException>(() => _host.ReadResourceAsync(WirePayload.Empty));

        Assert.That(exception.Message, Does.StartWith(EitherPayloadMessage));
    }

    [Test]
    public void ReadResource_WithJsonThatIsNull_ThrowsInvalidOperation()
    {
        Assert.ThrowsAsync<InvalidOperationException>(() => _host.ReadResourceAsync(WirePayload.OfJson("null")));
    }

    [Test]
    public async Task ReadResource_WhenTheProviderFindsNothing_ReturnsNoState()
    {
        _backend.ResourceIsGone = true;

        ProtocolTestObject read = await _host.ReadResourceAsync(WirePayload.OfMsgpack(new ProtocolTestObject { Name = ProtocolTestData.PriorName }));

        Assert.That(read, Is.Null);
    }

    [Test]
    public async Task ApplyResourceChange_WithNoPriorState_CreatesTheResource()
    {
        ProtocolTestObject planned = new ProtocolTestObject { Name = ProtocolTestData.PlannedName };

        ProtocolTestObject created = await _host.ApplyResourceChangeAsync(WirePayload.OfMsgpack(null), WirePayload.OfMsgpack(planned));

        Assert.That((created.Id, created.Name), Is.EqualTo((ProtocolTestData.GeneratedId, ProtocolTestData.PlannedName)));
    }

    [Test]
    public async Task ApplyResourceChange_WithAJsonPlannedState_CreatesTheResourceFromTheJson()
    {
        ProtocolTestObject created = await _host.ApplyResourceChangeAsync(WirePayload.OfMsgpack(null), WirePayload.OfJson(ResourceJson));

        Assert.That(created.Name, Is.EqualTo(JsonName));
    }

    [Test]
    public async Task ApplyResourceChange_WithAPriorAndAPlannedState_UpdatesTheResource()
    {
        ProtocolTestObject prior = new ProtocolTestObject { Id = ProtocolTestData.GeneratedId, Name = ProtocolTestData.PriorName };
        ProtocolTestObject planned = new ProtocolTestObject { Name = ProtocolTestData.PlannedName };

        ProtocolTestObject updated = await _host.ApplyResourceChangeAsync(WirePayload.OfMsgpack(prior), WirePayload.OfMsgpack(planned));

        Assert.That((updated.Id, updated.Name), Is.EqualTo((ProtocolTestData.GeneratedId, ProtocolTestData.PlannedName)));
    }

    [Test]
    public async Task ApplyResourceChange_WithNoPlannedState_DeletesThePriorResourceAndReturnsNoState()
    {
        ProtocolTestObject prior = new ProtocolTestObject { Id = ProtocolTestData.GeneratedId, Name = ProtocolTestData.PriorName };

        ProtocolTestObject result = await _host.ApplyResourceChangeAsync(WirePayload.OfMsgpack(prior), WirePayload.OfMsgpack(null));

        Assert.That(result, Is.Null);
        Assert.That(_backend.Deleted, Has.Count.EqualTo(1));
        Assert.That(_backend.Deleted[0].Id, Is.EqualTo(ProtocolTestData.GeneratedId));
    }

    [Test]
    public async Task ApplyResourceChange_WithNeitherAPriorNorAPlannedState_DeletesNothingToDelete()
    {
        // Characterizes today's behavior, not the intended contract: the provider is asked to delete a null resource.
        ProtocolTestObject result = await _host.ApplyResourceChangeAsync(WirePayload.OfMsgpack(null), WirePayload.OfMsgpack(null));

        Assert.That(result, Is.Null);
        Assert.That(_backend.Deleted, Is.EqualTo(new ProtocolTestObject[] { null }));
    }

    [Test]
    public void ApplyResourceChange_WithAnEmptyPlannedState_ThrowsAnArgumentException()
    {
        ArgumentException exception = Assert.ThrowsAsync<ArgumentException>(
            () => _host.ApplyResourceChangeAsync(WirePayload.OfMsgpack(null), WirePayload.Empty));

        Assert.That(exception.Message, Does.StartWith(EitherPayloadMessage));
    }

    [Test]
    public async Task ImportResourceState_ForTheDefaultImport_ReturnsOneResourceWithTheRequestedTypeName()
    {
        IReadOnlyList<ImportedState> imported = await _host.ImportResourceStateAsync(ProtocolTestData.ResourceTypeName, RequestedImportId);

        Assert.That(imported, Has.Count.EqualTo(1));
        Assert.That((imported[0].TypeName, imported[0].State.Id), Is.EqualTo((ProtocolTestData.ResourceTypeName, RequestedImportId)));
    }

    [Test]
    public async Task ImportResourceState_ForSeveralImportedResources_ReturnsEachInOrderWithTheRequestedTypeName()
    {
        _backend.ImportResult = new List<ProtocolTestObject>
        {
            new ProtocolTestObject { Id = FirstImportedId },
            new ProtocolTestObject { Id = SecondImportedId },
        };

        IReadOnlyList<ImportedState> imported = await _host.ImportResourceStateAsync(ProtocolTestData.ResourceTypeName, RequestedImportId);

        Assert.That(imported.Count, Is.EqualTo(2));
        Assert.That(new[] { imported[0].State.Id, imported[1].State.Id }, Is.EqualTo(new[] { FirstImportedId, SecondImportedId }));
        Assert.That(new[] { imported[0].TypeName, imported[1].TypeName }, Is.All.EqualTo(ProtocolTestData.ResourceTypeName));
    }

    [Test]
    public async Task ImportResourceState_WhenNothingIsImported_ReturnsNoResources()
    {
        _backend.ImportResult = new List<ProtocolTestObject>();

        IReadOnlyList<ImportedState> imported = await _host.ImportResourceStateAsync(ProtocolTestData.ResourceTypeName, RequestedImportId);

        Assert.That(imported, Is.Empty);
    }
}
