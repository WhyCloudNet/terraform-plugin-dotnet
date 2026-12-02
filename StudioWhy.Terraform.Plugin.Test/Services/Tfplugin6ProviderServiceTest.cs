using System.Threading.Tasks;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Testing;
using Tfplugin6;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// The RPCs only tfplugin6 has. The services answer them with an empty response, not an error and not a crash.
/// </summary>
[TestFixture]
[Category(TestCategory.Unit)]
internal class Tfplugin6ProviderServiceTest
{
    private Tfplugin6Protocol _protocol;

    [SetUp]
    public void SetUp()
    {
        _protocol = new Tfplugin6Protocol(new FakeProviderBackend(), new FakeHostApplicationLifetime(), hasConfigurator: true);
    }

    [Test]
    public async Task GetMetadata_ReturnsAnEmptyResponse()
    {
        GetMetadata.Types.Response response = await _protocol.Service.GetMetadata(new GetMetadata.Types.Request(), TestServerCallContext.Instance);

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.Resources, Is.Empty);
        Assert.That(response.DataSources, Is.Empty);
        Assert.That(response.Functions, Is.Empty);
    }

    [Test]
    public async Task CallFunction_ReturnsAnEmptyResponse()
    {
        CallFunction.Types.Response response = await _protocol.Service.CallFunction(new CallFunction.Types.Request(), TestServerCallContext.Instance);

        Assert.That(response.Error, Is.Null);
        Assert.That(response.Result, Is.Null);
    }

    [Test]
    public async Task GetFunctions_ReturnsAnEmptyResponse()
    {
        GetFunctions.Types.Response response = await _protocol.Service.GetFunctions(new GetFunctions.Types.Request(), TestServerCallContext.Instance);

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.Functions, Is.Empty);
    }

    [Test]
    public async Task MoveResourceState_ReturnsAnEmptyResponse()
    {
        MoveResourceState.Types.Response response = await _protocol.Service.MoveResourceState(new MoveResourceState.Types.Request(), TestServerCallContext.Instance);

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.TargetState, Is.Null);
    }
}
