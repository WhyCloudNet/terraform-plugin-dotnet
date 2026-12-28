using System.Threading.Tasks;
using Grpc.Core;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Testing;
using Tfplugin6;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// The RPCs only tfplugin6 has, and GetMetadata. GetMetadata answers with no diagnostics and no resources, data sources or functions; its server capabilities
/// are covered by ProviderService_Tests.GetMetadata_Called_ReturnsNoOptionalServerCapabilities. CallFunction, GetFunctions and MoveResourceState answer with an unsupported error.
/// The state store RPCs throw an Unimplemented status.
/// </summary>
[TestFixture]
[Category(TestCategory.Unit)]
internal class Tfplugin6ProviderService_Tests
{
    private const string UnsupportedCallFunction = "The CallFunction RPC is not supported by this provider.";
    private const string UnsupportedGetFunctions = "The GetFunctions RPC is not supported by this provider.";
    private const string UnsupportedMoveResourceState = "The MoveResourceState RPC is not supported by this provider.";
    private const string UnsupportedValidateStateStoreConfig = "The ValidateStateStoreConfig RPC is not supported by this provider.";
    private const string UnsupportedConfigureStateStore = "The ConfigureStateStore RPC is not supported by this provider.";
    private const string UnsupportedReadStateBytes = "The ReadStateBytes RPC is not supported by this provider.";
    private const string UnsupportedWriteStateBytes = "The WriteStateBytes RPC is not supported by this provider.";
    private const string UnsupportedLockState = "The LockState RPC is not supported by this provider.";
    private const string UnsupportedUnlockState = "The UnlockState RPC is not supported by this provider.";
    private const string UnsupportedGetStates = "The GetStates RPC is not supported by this provider.";
    private const string UnsupportedDeleteState = "The DeleteState RPC is not supported by this provider.";

    private Tfplugin6Protocol _protocol;

    [SetUp]
    public void SetUp()
    {
        _protocol = new Tfplugin6Protocol(new FakeProviderBackend(), new FakeHostApplicationLifetime(), hasConfigurator: true);
    }

    [Test]
    public async Task GetMetadata_Called_ReturnsNoDiagnosticsTypesOrFunctions()
    {
        GetMetadata.Types.Response response = await _protocol.Service.GetMetadata(new GetMetadata.Types.Request(), TestServerCallContext.Instance);

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.Resources, Is.Empty);
        Assert.That(response.DataSources, Is.Empty);
        Assert.That(response.Functions, Is.Empty);
    }

    [Test]
    public async Task CallFunction_WhenCalled_ReturnsAnUnsupportedError()
    {
        CallFunction.Types.Response response = await _protocol.Service.CallFunction(new CallFunction.Types.Request(), TestServerCallContext.Instance);

        Assert.That(response.Error?.Text, Is.EqualTo(UnsupportedCallFunction));
        Assert.That(response.Result, Is.Null);
    }

    [Test]
    public async Task GetFunctions_WhenCalled_ReturnsAnUnsupportedErrorAndNoFunctions()
    {
        GetFunctions.Types.Response response = await _protocol.Service.GetFunctions(new GetFunctions.Types.Request(), TestServerCallContext.Instance);

        Assert.That(response.Diagnostics, Has.Count.EqualTo(1));
        Assert.That(response.Diagnostics[0].Severity, Is.EqualTo(Diagnostic.Types.Severity.Error));
        Assert.That(response.Diagnostics[0].Detail, Is.EqualTo(UnsupportedGetFunctions));
        Assert.That(response.Functions, Is.Empty);
    }

    [Test]
    public async Task MoveResourceState_WhenCalled_ReturnsAnUnsupportedErrorAndNoState()
    {
        MoveResourceState.Types.Response response = await _protocol.Service.MoveResourceState(new MoveResourceState.Types.Request(), TestServerCallContext.Instance);

        Assert.That(response.Diagnostics, Has.Count.EqualTo(1));
        Assert.That(response.Diagnostics[0].Severity, Is.EqualTo(Diagnostic.Types.Severity.Error));
        Assert.That(response.Diagnostics[0].Detail, Is.EqualTo(UnsupportedMoveResourceState));
        Assert.That(response.TargetState, Is.Null);
    }

    [TestCase("ValidateStateStoreConfig", UnsupportedValidateStateStoreConfig)]
    [TestCase("ConfigureStateStore", UnsupportedConfigureStateStore)]
    [TestCase("ReadStateBytes", UnsupportedReadStateBytes)]
    [TestCase("WriteStateBytes", UnsupportedWriteStateBytes)]
    [TestCase("LockState", UnsupportedLockState)]
    [TestCase("UnlockState", UnsupportedUnlockState)]
    [TestCase("GetStates", UnsupportedGetStates)]
    [TestCase("DeleteState", UnsupportedDeleteState)]
    public async Task StateStoreRpc_Called_ThrowsUnimplementedWithTheRpcName(string rpc, string expectedDetail)
    {
        await Assert.ThatAsync(
            () => _protocol.CallUnsupportedRpcAsync(rpc),
            Throws.TypeOf<RpcException>()
                .With.Property(nameof(RpcException.StatusCode)).EqualTo(StatusCode.Unimplemented)
                .And.Property(nameof(RpcException.Status)).Property(nameof(Status.Detail)).EqualTo(expectedDetail));
    }
}
