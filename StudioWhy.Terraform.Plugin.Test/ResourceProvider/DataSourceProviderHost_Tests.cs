using System;
using System.Threading.Tasks;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Test.Services;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// The data source host of tfplugin5 and tfplugin6, called without the gRPC service.
/// </summary>
[TestFixture(ProtocolVersion.Tfplugin5, Category = TestCategory.Unit)]
[TestFixture(ProtocolVersion.Tfplugin6, Category = TestCategory.Unit)]
internal class DataSourceProviderHost_Tests
{
    private const string EitherPayloadMessage = "Either MessagePack or Json must be non-empty.";
    private const string JsonName = "from json";
    private const string ResourceJson = """
        {
          "id": "json-id",
          "name": "from json"
        }
        """;

    private readonly ProtocolVersion _version;
    private FakeProviderBackend _backend;
    private IHostHarness _host;

    public DataSourceProviderHost_Tests(ProtocolVersion version)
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
    public async Task ReadDataSource_WithAMessagePackConfig_ReturnsTheStateTheProviderRead()
    {
        ProtocolTestObject read = await _host.ReadDataSourceAsync(WirePayload.OfMsgpack(new ProtocolTestObject { Name = ProtocolTestData.PriorName }));

        Assert.That((read.Id, read.Name), Is.EqualTo((ProtocolTestData.GeneratedId, ProtocolTestData.PriorName)));
    }

    [Test]
    public async Task ReadDataSource_WithAJsonConfig_ReadsTheConfigFromTheJson()
    {
        ProtocolTestObject read = await _host.ReadDataSourceAsync(WirePayload.OfJson(ResourceJson));

        Assert.That(read.Name, Is.EqualTo(JsonName));
    }

    [Test]
    public void ReadDataSource_WithAnEmptyConfig_ThrowsAnArgumentException()
    {
        ArgumentException exception = Assert.ThrowsAsync<ArgumentException>(() => _host.ReadDataSourceAsync(WirePayload.Empty));

        Assert.That(exception.Message, Does.StartWith(EitherPayloadMessage));
    }

    [Test]
    public async Task ReadDataSource_WhenTheProviderFindsNothing_ReturnsNoState()
    {
        _backend.DataSourceIsEmpty = true;

        ProtocolTestObject read = await _host.ReadDataSourceAsync(WirePayload.OfMsgpack(new ProtocolTestObject { Name = ProtocolTestData.PriorName }));

        Assert.That(read, Is.Null);
    }
}
