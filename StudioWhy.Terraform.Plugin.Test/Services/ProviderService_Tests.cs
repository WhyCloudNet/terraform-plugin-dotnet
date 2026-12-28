using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Grpc.Core;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// Calls the tfplugin5 and tfplugin6 provider services directly, with no Terraform binary.
/// Every test runs once per protocol version.
/// </summary>
[TestFixture(ProtocolVersion.Tfplugin5)]
[TestFixture(ProtocolVersion.Tfplugin6)]
[Category(TestCategory.Unit)]
internal class ProviderService_Tests
{
    private readonly ProtocolVersion _version;
    private FakeProviderBackend _backend;
    private FakeHostApplicationLifetime _lifetime;
    private IProviderProtocol _protocol;

    public ProviderService_Tests(ProtocolVersion version)
    {
        _version = version;
    }

    /// <summary>
    /// Each RPC that takes a type name, with a type name that is registered for it.
    /// </summary>
    public static IEnumerable<TestCaseData> TypedRpcs()
    {
        yield return Rpc(
            "PlanResourceChange",
            ProtocolTestData.ResourceTypeName,
            (protocol, typeName) => protocol.PlanResourceChangeAsync(typeName, null, new ProtocolTestObject { Name = ProtocolTestData.PriorName }));
        yield return Rpc(
            "ApplyResourceChange",
            ProtocolTestData.ResourceTypeName,
            (protocol, typeName) => protocol.ApplyResourceChangeAsync(typeName, null, new ProtocolTestObject { Name = ProtocolTestData.PlannedName }));
        yield return Rpc(
            "ReadResource",
            ProtocolTestData.ResourceTypeName,
            (protocol, typeName) => protocol.ReadResourceAsync(typeName, new ProtocolTestObject { Name = ProtocolTestData.PriorName }));
        yield return Rpc(
            "ImportResourceState",
            ProtocolTestData.ResourceTypeName,
            (protocol, typeName) => protocol.ImportResourceStateAsync(typeName, ProtocolTestData.ImportedId));
        yield return Rpc(
            "UpgradeResourceState",
            ProtocolTestData.ResourceTypeName,
            (protocol, typeName) => protocol.UpgradeResourceStateAsync(typeName, ProtocolTestData.OldSchemaVersion, ProtocolTestData.OldStateJson));
        yield return Rpc(
            "ReadDataSource",
            ProtocolTestData.DataSourceTypeName,
            (protocol, typeName) => protocol.ReadDataSourceAsync(typeName, new ProtocolTestObject { Name = ProtocolTestData.PriorName }));
    }

    /// <summary>
    /// Each optional RPC of tfplugin5.10 and tfplugin6.11 that this provider does not support, with the detail of its Unimplemented status.
    /// </summary>
    public static IEnumerable<TestCaseData> UnsupportedRpcs()
    {
        yield return new TestCaseData("UpgradeResourceIdentity", "The UpgradeResourceIdentity RPC is not supported by this provider.").SetArgDisplayNames("UpgradeResourceIdentity");
        yield return new TestCaseData("GenerateResourceConfig", "The GenerateResourceConfig RPC is not supported by this provider.").SetArgDisplayNames("GenerateResourceConfig");
        yield return new TestCaseData("ValidateEphemeralResourceConfig", "The ValidateEphemeralResourceConfig RPC is not supported by this provider.").SetArgDisplayNames("ValidateEphemeralResourceConfig");
        yield return new TestCaseData("OpenEphemeralResource", "The OpenEphemeralResource RPC is not supported by this provider.").SetArgDisplayNames("OpenEphemeralResource");
        yield return new TestCaseData("RenewEphemeralResource", "The RenewEphemeralResource RPC is not supported by this provider.").SetArgDisplayNames("RenewEphemeralResource");
        yield return new TestCaseData("CloseEphemeralResource", "The CloseEphemeralResource RPC is not supported by this provider.").SetArgDisplayNames("CloseEphemeralResource");
        yield return new TestCaseData("ListResource", "The ListResource RPC is not supported by this provider.").SetArgDisplayNames("ListResource");
        yield return new TestCaseData("ValidateListResourceConfig", "The ValidateListResourceConfig RPC is not supported by this provider.").SetArgDisplayNames("ValidateListResourceConfig");
        yield return new TestCaseData("PlanAction", "The PlanAction RPC is not supported by this provider.").SetArgDisplayNames("PlanAction");
        yield return new TestCaseData("InvokeAction", "The InvokeAction RPC is not supported by this provider.").SetArgDisplayNames("InvokeAction");
        yield return new TestCaseData("ValidateActionConfig", "The ValidateActionConfig RPC is not supported by this provider.").SetArgDisplayNames("ValidateActionConfig");
    }

    [SetUp]
    public void SetUp()
    {
        _backend = new FakeProviderBackend();
        _lifetime = new FakeHostApplicationLifetime();
        _protocol = CreateProtocol(hasConfigurator: true);
    }

    [Test]
    public async Task GetProviderSchema_WhenResourcesAndDataSourcesAreRegistered_ListsTheRegisteredResourcesAndDataSources()
    {
        ProtocolSchema schema = await _protocol.GetProviderSchemaAsync();

        Assert.That(schema.ResourceTypes, Is.EqualTo(new[] { ProtocolTestData.ResourceTypeName }));
        Assert.That(schema.DataSourceTypes, Is.EqualTo(new[] { ProtocolTestData.DataSourceTypeName }));
    }

    [Test]
    public async Task GetProviderSchema_WithAConfigurator_DescribesTheProviderConfiguration()
    {
        ProtocolSchema schema = await _protocol.GetProviderSchemaAsync();

        Assert.That(schema.ProviderAttributes, Is.EquivalentTo(new[] { ProtocolTestData.IdAttribute, ProtocolTestData.NameAttribute }));
    }

    [Test]
    public async Task GetProviderSchema_WithoutAConfigurator_HasNoProviderAttributes()
    {
        ProtocolSchema schema = await CreateProtocol(hasConfigurator: false).GetProviderSchemaAsync();

        Assert.That(schema.ProviderAttributes, Is.Empty);
    }

    [Test]
    public async Task ValidateProviderConfig_WhenTheConfigurationIsValid_ReturnsNoDiagnostics()
    {
        ProtocolResponse response = await _protocol.ValidateProviderConfigAsync(new ProtocolTestObject { Name = ProtocolTestData.PriorName });

        Assert.That(response.Diagnostics, Is.Empty);
    }

    [Test]
    public async Task ConfigureProvider_WhenAConfiguratorIsRegistered_PassesTheConfigurationToTheConfigurator()
    {
        ProtocolResponse response = await _protocol.ConfigureProviderAsync(new ProtocolTestObject { Name = ProtocolTestData.PriorName });

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(_backend.Configured.Name, Is.EqualTo(ProtocolTestData.PriorName));
    }

    [Test]
    public async Task ConfigureProvider_WithoutAConfigurator_ReturnsNoDiagnostics()
    {
        ProtocolResponse response = await CreateProtocol(hasConfigurator: false).ConfigureProviderAsync(new ProtocolTestObject { Name = ProtocolTestData.PriorName });

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(_backend.Configured, Is.Null);
    }

    [Test]
    public async Task ConfigureProvider_WhenTheConfiguratorFails_ReturnsAnErrorWithTheProviderMessage()
    {
        _backend.Failure = new TerraformResourceProviderException(ProtocolTestData.ProviderFailureMessage);

        ProtocolResponse response = await _protocol.ConfigureProviderAsync(new ProtocolTestObject { Name = ProtocolTestData.PriorName });

        Assert.That(response.ErrorDiagnostics, Is.EqualTo(new[] { ProtocolTestData.ProviderFailureMessage }));
    }

    /// <summary>
    /// The service calls the configurator by reflection, so a configurator that throws before its first await arrives as a TargetInvocationException.
    /// </summary>
    [Test]
    public async Task ConfigureProvider_WhenTheConfiguratorThrowsBeforeItsFirstAwait_ReturnsAnErrorWithTheProviderMessage()
    {
        _backend.Failure = new TerraformResourceProviderException(ProtocolTestData.ProviderFailureMessage);
        _backend.FailureIsThrownByTheCall = true;

        ProtocolResponse response = await _protocol.ConfigureProviderAsync(new ProtocolTestObject { Name = ProtocolTestData.PriorName });

        Assert.That(response.ErrorDiagnostics, Is.EqualTo(new[] { ProtocolTestData.ProviderFailureMessage }));
    }

    [Test]
    public void ConfigureProvider_WhenTheConfiguratorThrowsAnotherException_ThrowsItUnchanged()
    {
        _backend.Failure = new InvalidOperationException(ProtocolTestData.UnexpectedFailureMessage);

        Assert.That(
            () => _protocol.ConfigureProviderAsync(new ProtocolTestObject { Name = ProtocolTestData.PriorName }),
            Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo(ProtocolTestData.UnexpectedFailureMessage));
    }

    [Test]
    public async Task ValidateResourceConfig_WhenTheConfigurationIsValid_ReturnsNoDiagnostics()
    {
        ProtocolResponse response = await _protocol.ValidateResourceConfigAsync(ProtocolTestData.ResourceTypeName, new ProtocolTestObject { Name = ProtocolTestData.PriorName });

        Assert.That(response.Diagnostics, Is.Empty);
    }

    [Test]
    public async Task ValidateDataResourceConfig_WhenTheConfigurationIsValid_ReturnsNoDiagnostics()
    {
        ProtocolResponse response = await _protocol.ValidateDataResourceConfigAsync(ProtocolTestData.DataSourceTypeName, new ProtocolTestObject { Name = ProtocolTestData.PriorName });

        Assert.That(response.Diagnostics, Is.Empty);
    }

    [Test]
    public async Task PlanResourceChange_WhenTheProviderPlansTheChange_ReturnsTheStateTheProviderPlanned()
    {
        ProtocolResponse response = await _protocol.PlanResourceChangeAsync(
            ProtocolTestData.ResourceTypeName, null, new ProtocolTestObject { Name = ProtocolTestData.PriorName });

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.States, Has.Count.EqualTo(1));
        Assert.That(response.States[0].Name, Is.EqualTo(ProtocolTestData.PlannedName));
    }

    [Test]
    public async Task ApplyResourceChange_WithoutAPriorState_CreatesTheResource()
    {
        ProtocolResponse response = await _protocol.ApplyResourceChangeAsync(
            ProtocolTestData.ResourceTypeName, null, new ProtocolTestObject { Name = ProtocolTestData.PlannedName });

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.States, Has.Count.EqualTo(1));
        Assert.That(response.States[0].Id, Is.EqualTo(ProtocolTestData.GeneratedId));
        Assert.That(response.States[0].Name, Is.EqualTo(ProtocolTestData.PlannedName));
    }

    [Test]
    public async Task ApplyResourceChange_WithAPriorAndAPlannedState_UpdatesTheResource()
    {
        ProtocolResponse response = await _protocol.ApplyResourceChangeAsync(
            ProtocolTestData.ResourceTypeName,
            new ProtocolTestObject { Id = ProtocolTestData.GeneratedId, Name = ProtocolTestData.PriorName },
            new ProtocolTestObject { Name = ProtocolTestData.PlannedName });

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.States, Has.Count.EqualTo(1));
        Assert.That(response.States[0].Id, Is.EqualTo(ProtocolTestData.GeneratedId));
        Assert.That(response.States[0].Name, Is.EqualTo(ProtocolTestData.PlannedName));
    }

    [Test]
    public async Task ApplyResourceChange_WithoutAPlannedState_DeletesTheResource()
    {
        ProtocolResponse response = await _protocol.ApplyResourceChangeAsync(
            ProtocolTestData.ResourceTypeName,
            new ProtocolTestObject { Id = ProtocolTestData.GeneratedId, Name = ProtocolTestData.PriorName },
            null);

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.States, Is.Empty);
        Assert.That(_backend.Deleted, Has.Count.EqualTo(1));
        Assert.That(_backend.Deleted[0].Id, Is.EqualTo(ProtocolTestData.GeneratedId));
    }

    [Test]
    public async Task ReadResource_WhenTheProviderReadsTheResource_ReturnsTheStateTheProviderRead()
    {
        ProtocolResponse response = await _protocol.ReadResourceAsync(
            ProtocolTestData.ResourceTypeName, new ProtocolTestObject { Id = ProtocolTestData.GeneratedId, Name = ProtocolTestData.PriorName });

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.States, Has.Count.EqualTo(1));
        Assert.That(response.States[0].Id, Is.EqualTo(ProtocolTestData.GeneratedId));
    }

    [Test]
    public async Task ReadResource_WhenTheProviderFindsNothing_ReturnsNoState()
    {
        _backend.ResourceIsGone = true;

        ProtocolResponse response = await _protocol.ReadResourceAsync(
            ProtocolTestData.ResourceTypeName, new ProtocolTestObject { Id = ProtocolTestData.GeneratedId, Name = ProtocolTestData.PriorName });

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.States, Is.Empty);
    }

    [Test]
    public async Task ImportResourceState_WhenTheResourceIsImported_ReturnsTheImportedResources()
    {
        ProtocolResponse response = await _protocol.ImportResourceStateAsync(ProtocolTestData.ResourceTypeName, ProtocolTestData.ImportedId);

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.States, Has.Count.EqualTo(1));
        Assert.That(response.States[0].Id, Is.EqualTo(ProtocolTestData.ImportedId));
    }

    [Test]
    public async Task UpgradeResourceState_WhenTheStateHasAnOldVersion_PassesTheOldVersionAndStateToTheUpgrader()
    {
        ProtocolResponse response = await _protocol.UpgradeResourceStateAsync(
            ProtocolTestData.ResourceTypeName, ProtocolTestData.OldSchemaVersion, ProtocolTestData.OldStateJson);

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.States, Has.Count.EqualTo(1));
        Assert.That(response.States[0].Name, Is.EqualTo(ProtocolTestData.UpgradedName));
        Assert.That(_backend.UpgradedFromVersion, Is.EqualTo(ProtocolTestData.OldSchemaVersion));
        Assert.That(_backend.UpgradedFromJson, Is.EqualTo(ProtocolTestData.OldStateJson));
    }

    [Test]
    public async Task UpgradeResourceState_WithTheDefaultUpgraderForTheCurrentVersion_ReturnsTheStateWithoutDiagnostics()
    {
        IProviderProtocol protocol = CreateProtocol(hasConfigurator: true, DefaultUpgrader());

        ProtocolResponse response = await protocol.UpgradeResourceStateAsync(
            ProtocolTestData.ResourceTypeName, ProtocolTestData.CurrentSchemaVersion, ProtocolTestData.OldStateJson);

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.States.Single().Name, Is.EqualTo(ProtocolTestData.OldName));
    }

    [Test]
    public async Task UpgradeResourceState_WithTheDefaultUpgraderForAnOlderVersion_ReturnsTheStateWithoutDiagnostics()
    {
        IProviderProtocol protocol = CreateProtocol(hasConfigurator: true, DefaultUpgrader());

        ProtocolResponse response = await protocol.UpgradeResourceStateAsync(
            ProtocolTestData.ResourceTypeName, ProtocolTestData.OldSchemaVersion, ProtocolTestData.OldStateJson);

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.States.Single().Name, Is.EqualTo(ProtocolTestData.OldName));
    }

    [Test]
    public async Task UpgradeResourceState_WithTheDefaultUpgraderForANewerVersion_ReturnsAnErrorDiagnosticAndNoState()
    {
        IProviderProtocol protocol = CreateProtocol(hasConfigurator: true, DefaultUpgrader());

        ProtocolResponse response = await protocol.UpgradeResourceStateAsync(
            ProtocolTestData.ResourceTypeName, ProtocolTestData.NewerSchemaVersion, ProtocolTestData.OldStateJson);

        Assert.That(response.ErrorDiagnostics, Has.Count.EqualTo(1));
        Assert.That(response.ErrorDiagnostics[0], Does.Contain(nameof(ProtocolTestObject)));
        Assert.That(response.ErrorDiagnostics[0], Does.Contain($"schema version {ProtocolTestData.NewerSchemaVersion}"));
        Assert.That(response.ErrorDiagnostics[0], Does.Contain($"0 to {ProtocolTestData.CurrentSchemaVersion}"));
        Assert.That(response.States, Is.Empty);
    }

    private static IResourceUpgrader<ProtocolTestObject> DefaultUpgrader()
    {
        return new DefaultResourceUpgrader<ProtocolTestObject>(new DefaultDynamicValueSerializer(), new TerraformAttributeResolver());
    }

    [Test]
    public async Task ReadDataSource_WhenTheProviderReadsTheDataSource_ReturnsTheStateTheProviderRead()
    {
        ProtocolResponse response = await _protocol.ReadDataSourceAsync(
            ProtocolTestData.DataSourceTypeName, new ProtocolTestObject { Name = ProtocolTestData.PriorName });

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.States, Has.Count.EqualTo(1));
        Assert.That(response.States[0].Id, Is.EqualTo(ProtocolTestData.GeneratedId));
        Assert.That(response.States[0].Name, Is.EqualTo(ProtocolTestData.PriorName));
    }

    [Test]
    public async Task ReadDataSource_WithAResourceTypeName_ReturnsAnUnknownTypeDiagnostic()
    {
        ProtocolResponse response = await _protocol.ReadDataSourceAsync(
            ProtocolTestData.ResourceTypeName, new ProtocolTestObject { Name = ProtocolTestData.PriorName });

        Assert.That(response.Diagnostics, Is.EqualTo(new[] { ProtocolTestData.UnknownTypeDiagnostic }));
    }

    [Test]
    public async Task StopProvider_WhenCalled_StopsTheApplication()
    {
        ProtocolResponse response = await _protocol.StopProviderAsync();

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(_lifetime.StopRequests, Is.EqualTo(1));
    }

    [TestCaseSource(nameof(TypedRpcs))]
    public async Task TypedRpc_WithAnUnknownTypeName_ReturnsAnUnknownTypeDiagnostic(string rpc, string typeName, Func<IProviderProtocol, string, Task<ProtocolResponse>> call)
    {
        ProtocolResponse response = await call(_protocol, ProtocolTestData.UnknownTypeName);

        Assert.That(response.Diagnostics, Is.EqualTo(new[] { ProtocolTestData.UnknownTypeDiagnostic }), rpc);
        Assert.That(response.States, Is.Empty, rpc);
    }

    [TestCaseSource(nameof(TypedRpcs))]
    public async Task TypedRpc_WhenTheProviderFails_ReturnsAnErrorWithTheProviderMessage(string rpc, string typeName, Func<IProviderProtocol, string, Task<ProtocolResponse>> call)
    {
        _backend.Failure = new TerraformResourceProviderException(ProtocolTestData.ProviderFailureMessage);

        ProtocolResponse response = await call(_protocol, typeName);

        Assert.That(response.ErrorDiagnostics, Is.EqualTo(new[] { ProtocolTestData.ProviderFailureMessage }), rpc);
        Assert.That(response.States, Is.Empty, rpc);
    }

    [TestCaseSource(nameof(TypedRpcs))]
    public async Task TypedRpc_WhenTheProviderThrowsBeforeItsFirstAwait_ReturnsAnErrorWithTheProviderMessage(string rpc, string typeName, Func<IProviderProtocol, string, Task<ProtocolResponse>> call)
    {
        _backend.Failure = new TerraformResourceProviderException(ProtocolTestData.ProviderFailureMessage);
        _backend.FailureIsThrownByTheCall = true;

        ProtocolResponse response = await call(_protocol, typeName);

        Assert.That(response.ErrorDiagnostics, Is.EqualTo(new[] { ProtocolTestData.ProviderFailureMessage }), rpc);
        Assert.That(response.States, Is.Empty, rpc);
    }

    /// <summary>
    /// Only <see cref="TerraformResourceProviderException"/> becomes a diagnostic. Any other exception reaches the gRPC server unchanged.
    /// </summary>
    [TestCaseSource(nameof(TypedRpcs))]
    public void TypedRpc_WhenTheProviderThrowsAnotherException_ThrowsItUnchanged(string rpc, string typeName, Func<IProviderProtocol, string, Task<ProtocolResponse>> call)
    {
        _backend.Failure = new InvalidOperationException(ProtocolTestData.UnexpectedFailureMessage);

        Assert.That(
            () => call(_protocol, typeName),
            Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo(ProtocolTestData.UnexpectedFailureMessage),
            rpc);
    }

    [Test]
    public async Task GetProviderSchema_Called_ReturnsNoOptionalServerCapabilities()
    {
        ProtocolSchema schema = await _protocol.GetProviderSchemaAsync();

        Assert.That(
            schema.ServerCapabilities,
            Is.EqualTo(new ProtocolServerCapabilities(PlanDestroy: false, GetProviderSchemaOptional: false, MoveResourceState: false, GenerateResourceConfig: false)));
    }

    [Test]
    public async Task GetMetadata_Called_ReturnsNoOptionalServerCapabilities()
    {
        ProtocolServerCapabilities capabilities = await _protocol.GetMetadataServerCapabilitiesAsync();

        Assert.That(
            capabilities,
            Is.EqualTo(new ProtocolServerCapabilities(PlanDestroy: false, GetProviderSchemaOptional: false, MoveResourceState: false, GenerateResourceConfig: false)));
    }

    [Test]
    public async Task GetResourceIdentitySchemas_WithoutIdentities_ReturnsAnEmptyResponse()
    {
        ProtocolIdentitySchemas schemas = await _protocol.GetResourceIdentitySchemasAsync();

        Assert.That(schemas.ResourceTypes, Is.Empty);
        Assert.That(schemas.Diagnostics, Is.Empty);
    }

    [TestCaseSource(nameof(UnsupportedRpcs))]
    public async Task UnsupportedRpc_Called_ThrowsUnimplementedWithTheRpcName(string rpc, string expectedDetail)
    {
        await Assert.ThatAsync(
            () => _protocol.CallUnsupportedRpcAsync(rpc),
            Throws.TypeOf<RpcException>()
                .With.Property(nameof(RpcException.StatusCode)).EqualTo(StatusCode.Unimplemented)
                .And.Property(nameof(RpcException.Status)).Property(nameof(Status.Detail)).EqualTo(expectedDetail));
    }

    [Test]
    public async Task ValidateResourceConfig_WithClientCapabilities_ReturnsNoDiagnostics()
    {
        _protocol.SendsClientCapabilities = true;

        ProtocolResponse response = await _protocol.ValidateResourceConfigAsync(ProtocolTestData.ResourceTypeName, new ProtocolTestObject { Name = ProtocolTestData.PriorName });

        Assert.That(response.Diagnostics, Is.Empty);
    }

    [Test]
    public async Task ConfigureProvider_WithClientCapabilities_PassesTheConfigurationToTheConfigurator()
    {
        _protocol.SendsClientCapabilities = true;

        ProtocolResponse response = await _protocol.ConfigureProviderAsync(new ProtocolTestObject { Name = ProtocolTestData.PriorName });

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(_backend.Configured.Name, Is.EqualTo(ProtocolTestData.PriorName));
    }

    [TestCaseSource(nameof(TypedRpcs))]
    public async Task TypedRpc_WithClientCapabilities_ReturnsNoErrorAndNoDeferral(string rpc, string typeName, Func<IProviderProtocol, string, Task<ProtocolResponse>> call)
    {
        _protocol.SendsClientCapabilities = true;

        ProtocolResponse response = await call(_protocol, typeName);

        Assert.That(response.ErrorDiagnostics, Is.Empty, rpc);
        Assert.That(response.Deferred, Is.False, rpc);
    }

    private static TestCaseData Rpc(string rpc, string typeName, Func<IProviderProtocol, string, Task<ProtocolResponse>> call)
    {
        return new TestCaseData(rpc, typeName, call).SetArgDisplayNames(rpc);
    }

    private IProviderProtocol CreateProtocol(bool hasConfigurator, IResourceUpgrader<ProtocolTestObject> upgrader = null)
    {
        return _version switch
        {
            ProtocolVersion.Tfplugin5 => new Tfplugin5Protocol(_backend, _lifetime, hasConfigurator, upgrader),
            ProtocolVersion.Tfplugin6 => new Tfplugin6Protocol(_backend, _lifetime, hasConfigurator, upgrader),
            _ => throw new ArgumentOutOfRangeException(nameof(_version), _version, null),
        };
    }
}
