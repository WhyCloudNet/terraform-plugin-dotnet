using System.Threading.Tasks;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Testing;
using Tfplugin6;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// The RPCs only tfplugin6 has. GetMetadata answers with an empty response. The three this host does not implement answer with an unsupported error.
/// </summary>
[TestFixture]
[Category(TestCategory.Unit)]
internal class Tfplugin6ProviderService_Tests
{
    private const string UnsupportedCallFunction = "The CallFunction RPC is not supported by this provider.";
    private const string UnsupportedGetFunctions = "The GetFunctions RPC is not supported by this provider.";
    private const string UnsupportedMoveResourceState = "The MoveResourceState RPC is not supported by this provider.";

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
    public async Task CallFunction_ReturnsAnUnsupportedError()
    {
        CallFunction.Types.Response response = await _protocol.Service.CallFunction(new CallFunction.Types.Request(), TestServerCallContext.Instance);

        Assert.That(response.Error?.Text, Is.EqualTo(UnsupportedCallFunction));
        Assert.That(response.Result, Is.Null);
    }

    [Test]
    public async Task GetFunctions_ReturnsAnUnsupportedErrorAndNoFunctions()
    {
        GetFunctions.Types.Response response = await _protocol.Service.GetFunctions(new GetFunctions.Types.Request(), TestServerCallContext.Instance);

        Assert.That(response.Diagnostics, Has.Count.EqualTo(1));
        Assert.That(response.Diagnostics[0].Severity, Is.EqualTo(Diagnostic.Types.Severity.Error));
        Assert.That(response.Diagnostics[0].Detail, Is.EqualTo(UnsupportedGetFunctions));
        Assert.That(response.Functions, Is.Empty);
    }

    [Test]
    public async Task MoveResourceState_ReturnsAnUnsupportedErrorAndNoState()
    {
        MoveResourceState.Types.Response response = await _protocol.Service.MoveResourceState(new MoveResourceState.Types.Request(), TestServerCallContext.Instance);

        Assert.That(response.Diagnostics, Has.Count.EqualTo(1));
        Assert.That(response.Diagnostics[0].Severity, Is.EqualTo(Diagnostic.Types.Severity.Error));
        Assert.That(response.Diagnostics[0].Detail, Is.EqualTo(UnsupportedMoveResourceState));
        Assert.That(response.TargetState, Is.Null);
    }
}
