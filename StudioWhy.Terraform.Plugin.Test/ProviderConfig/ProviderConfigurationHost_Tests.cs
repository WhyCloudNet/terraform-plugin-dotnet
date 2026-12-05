using System;
using System.Threading.Tasks;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Test.ResourceProvider;
using StudioWhy.Terraform.Plugin.Test.Services;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.ProviderConfig;

/// <summary>
/// The provider configuration host of tfplugin5 and tfplugin6, called without the gRPC service.
/// </summary>
[TestFixture(ProtocolVersion.Tfplugin5, Category = TestCategory.Unit)]
[TestFixture(ProtocolVersion.Tfplugin6, Category = TestCategory.Unit)]
internal class ProviderConfigurationHost_Tests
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

    public ProviderConfigurationHost_Tests(ProtocolVersion version)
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
    public async Task ConfigureProvider_WithAMessagePackConfig_PassesItToTheConfigurator()
    {
        await _host.ConfigureProviderAsync(WirePayload.OfMsgpack(new ProtocolTestObject { Name = ProtocolTestData.PlannedName }));

        Assert.That(_backend.Configured.Name, Is.EqualTo(ProtocolTestData.PlannedName));
    }

    [Test]
    public async Task ConfigureProvider_WithAJsonConfig_PassesItToTheConfigurator()
    {
        await _host.ConfigureProviderAsync(WirePayload.OfJson(ResourceJson));

        Assert.That(_backend.Configured.Name, Is.EqualTo(JsonName));
    }

    [Test]
    public void ConfigureProvider_WithAnEmptyConfig_ThrowsAnArgumentExceptionAndDoesNotConfigure()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => _host.ConfigureProviderAsync(WirePayload.Empty));

        Assert.That(exception.Message, Does.StartWith(EitherPayloadMessage));
        Assert.That(_backend.Configured, Is.Null);
    }

    [Test]
    public void ConfigureProvider_WhenTheConfiguratorFails_FaultsWithTheProviderException()
    {
        _backend.Failure = new TerraformResourceProviderException(ProtocolTestData.ProviderFailureMessage);

        TerraformResourceProviderException exception = Assert.ThrowsAsync<TerraformResourceProviderException>(
            () => _host.ConfigureProviderAsync(WirePayload.OfMsgpack(new ProtocolTestObject { Name = ProtocolTestData.PlannedName })));

        Assert.That(exception.Message, Is.EqualTo(ProtocolTestData.ProviderFailureMessage));
    }
}
