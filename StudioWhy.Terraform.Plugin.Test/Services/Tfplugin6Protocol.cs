using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Google.Protobuf;
using Google.Protobuf.Collections;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using StudioWhy.Terraform.Plugin.ProviderConfig;
using StudioWhy.Terraform.Plugin.ProviderConfig.Tfplugin6;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Tfplugin6;
using StudioWhy.Terraform.Plugin.Schemas.Types.Tfplugin6;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Services.Tfplugin6;
using Tfplugin6;

namespace StudioWhy.Terraform.Plugin.Test.Services;

internal sealed class Tfplugin6Protocol : IProviderProtocol
{
    private readonly TerraformProviderService _service;

    public Tfplugin6Protocol(FakeProviderBackend backend, FakeHostApplicationLifetime lifetime, bool hasConfigurator, IResourceUpgrader<ProtocolTestObject> upgrader = null)
    {
        ISchemaBuilder schemaBuilder = new SchemaBuilder(NullLogger<SchemaBuilder>.Instance, new TerraformTypeBuilder(), new TerraformAttributeResolver());
        ResourceRegistry registry = new ResourceRegistry(
            schemaBuilder,
            new[] { new ResourceRegistryRegistration(ProtocolTestData.ResourceTypeName, typeof(ProtocolTestObject)) },
            new[] { new DataSourceRegistryRegistration(ProtocolTestData.DataSourceTypeName, typeof(ProtocolTestObject)) });
        ProviderConfigurationRegistry configuration = hasConfigurator
            ? new ProviderConfigurationRegistry(schemaBuilder.BuildSchema(typeof(ProtocolTestObject)), typeof(ProtocolTestObject))
            : null;

        ServiceProvider services = new ServiceCollection()
            .AddSingleton<IResourceProvider<ProtocolTestObject>>(backend)
            .AddSingleton<IDataSourceProvider<ProtocolTestObject>>(backend)
            .AddSingleton<IResourceUpgrader<ProtocolTestObject>>(upgrader ?? backend)
            .AddSingleton<IProviderConfigurator<ProtocolTestObject>>(backend)
            .AddSingleton<IDynamicValueSerializer, DefaultDynamicValueSerializer>()
            .AddTransient(typeof(ProviderConfigurationHost<>))
            .AddTransient(typeof(ResourceProviderHost<>))
            .AddTransient(typeof(DataSourceProviderHost<>))
            .BuildServiceProvider();

        _service = new TerraformProviderService(lifetime, registry, services, configuration);
    }

    public TerraformProviderService Service => _service;

    public bool SendsClientCapabilities { get; set; }

    public async Task<ProtocolSchema> GetProviderSchemaAsync()
    {
        GetProviderSchema.Types.Response response = await _service.GetProviderSchema(new GetProviderSchema.Types.Request(), TestServerCallContext.Instance);
        return new ProtocolSchema(
            response.Provider.Block.Attributes.Select(attribute => attribute.Name).ToList(),
            response.ResourceSchemas.Keys.ToList(),
            response.DataSourceSchemas.Keys.ToList())
        {
            ServerCapabilities = ToCapabilities(response.ServerCapabilities),
        };
    }

    public async Task<ProtocolResponse> ValidateProviderConfigAsync(ProtocolTestObject config)
    {
        ValidateProviderConfig.Types.Response response = await _service.ValidateProviderConfig(
            new ValidateProviderConfig.Types.Request { Config = ToDynamicValue(config) }, TestServerCallContext.Instance);
        return ToResponse(response.Diagnostics);
    }

    public async Task<ProtocolResponse> ConfigureProviderAsync(ProtocolTestObject config)
    {
        ConfigureProvider.Types.Response response = await _service.ConfigureProvider(
            new ConfigureProvider.Types.Request { ClientCapabilities = CurrentClientCapabilities(), TerraformVersion = ProtocolTestData.TerraformVersion, Config = ToDynamicValue(config) }, TestServerCallContext.Instance);
        return ToResponse(response.Diagnostics);
    }

    public async Task<ProtocolResponse> ValidateResourceConfigAsync(string typeName, ProtocolTestObject config)
    {
        ValidateResourceConfig.Types.Response response = await _service.ValidateResourceConfig(
            new ValidateResourceConfig.Types.Request { ClientCapabilities = CurrentClientCapabilities(), TypeName = typeName, Config = ToDynamicValue(config) }, TestServerCallContext.Instance);
        return ToResponse(response.Diagnostics);
    }

    public async Task<ProtocolResponse> ValidateDataResourceConfigAsync(string typeName, ProtocolTestObject config)
    {
        ValidateDataResourceConfig.Types.Response response = await _service.ValidateDataResourceConfig(
            new ValidateDataResourceConfig.Types.Request { TypeName = typeName, Config = ToDynamicValue(config) }, TestServerCallContext.Instance);
        return ToResponse(response.Diagnostics);
    }

    public async Task<ProtocolResponse> PlanResourceChangeAsync(string typeName, ProtocolTestObject prior, ProtocolTestObject proposed)
    {
        PlanResourceChange.Types.Response response = await _service.PlanResourceChange(
            new PlanResourceChange.Types.Request { ClientCapabilities = CurrentClientCapabilities(), TypeName = typeName, PriorState = ToDynamicValue(prior), ProposedNewState = ToDynamicValue(proposed) },
            TestServerCallContext.Instance);
        return ToResponse(response.Diagnostics, response.PlannedState) with { Deferred = response.Deferred is not null };
    }

    public async Task<ProtocolResponse> ApplyResourceChangeAsync(string typeName, ProtocolTestObject prior, ProtocolTestObject planned)
    {
        ApplyResourceChange.Types.Response response = await _service.ApplyResourceChange(
            new ApplyResourceChange.Types.Request { TypeName = typeName, PriorState = ToDynamicValue(prior), PlannedState = ToDynamicValue(planned) },
            TestServerCallContext.Instance);
        return ToResponse(response.Diagnostics, response.NewState);
    }

    public async Task<ProtocolResponse> ReadResourceAsync(string typeName, ProtocolTestObject current)
    {
        ReadResource.Types.Response response = await _service.ReadResource(
            new ReadResource.Types.Request { ClientCapabilities = CurrentClientCapabilities(), TypeName = typeName, CurrentState = ToDynamicValue(current) }, TestServerCallContext.Instance);
        return ToResponse(response.Diagnostics, response.NewState) with { Deferred = response.Deferred is not null };
    }

    public async Task<ProtocolResponse> ImportResourceStateAsync(string typeName, string id)
    {
        ImportResourceState.Types.Response response = await _service.ImportResourceState(
            new ImportResourceState.Types.Request { ClientCapabilities = CurrentClientCapabilities(), TypeName = typeName, Id = id }, TestServerCallContext.Instance);
        return ToResponse(response.Diagnostics, response.ImportedResources.Select(imported => imported.State).ToArray()) with { Deferred = response.Deferred is not null };
    }

    public async Task<ProtocolResponse> UpgradeResourceStateAsync(string typeName, long version, string rawStateJson)
    {
        UpgradeResourceState.Types.Response response = await _service.UpgradeResourceState(
            new UpgradeResourceState.Types.Request
            {
                TypeName = typeName,
                Version = version,
                RawState = new RawState { Json = ByteString.CopyFromUtf8(rawStateJson) },
            },
            TestServerCallContext.Instance);
        return ToResponse(response.Diagnostics, response.UpgradedState);
    }

    public async Task<ProtocolResponse> ReadDataSourceAsync(string typeName, ProtocolTestObject config)
    {
        ReadDataSource.Types.Response response = await _service.ReadDataSource(
            new ReadDataSource.Types.Request { ClientCapabilities = CurrentClientCapabilities(), TypeName = typeName, Config = ToDynamicValue(config) }, TestServerCallContext.Instance);
        return ToResponse(response.Diagnostics, response.State) with { Deferred = response.Deferred is not null };
    }

    public async Task<ProtocolResponse> StopProviderAsync()
    {
        StopProvider.Types.Response response = await _service.StopProvider(new StopProvider.Types.Request(), TestServerCallContext.Instance);
        return new ProtocolResponse(response.Error.Length == 0 ? Array.Empty<string>() : new[] { response.Error }, Array.Empty<string>(), Array.Empty<ProtocolTestObject>());
    }

    public async Task<ProtocolServerCapabilities> GetMetadataServerCapabilitiesAsync()
    {
        GetMetadata.Types.Response response = await _service.GetMetadata(new GetMetadata.Types.Request(), TestServerCallContext.Instance);
        return ToCapabilities(response.ServerCapabilities);
    }

    public async Task<ProtocolIdentitySchemas> GetResourceIdentitySchemasAsync()
    {
        GetResourceIdentitySchemas.Types.Response response = await _service.GetResourceIdentitySchemas(
            new GetResourceIdentitySchemas.Types.Request(), TestServerCallContext.Instance);
        return new ProtocolIdentitySchemas(
            response.IdentitySchemas.Keys.ToList(),
            response.Diagnostics.Select(diagnostic => diagnostic.Detail).ToList());
    }

    public Task CallUnsupportedRpcAsync(string rpc)
    {
        return rpc switch
        {
            nameof(TerraformProviderService.UpgradeResourceIdentity) => _service.UpgradeResourceIdentity(new UpgradeResourceIdentity.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.GenerateResourceConfig) => _service.GenerateResourceConfig(new GenerateResourceConfig.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.ValidateEphemeralResourceConfig) => _service.ValidateEphemeralResourceConfig(new ValidateEphemeralResourceConfig.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.OpenEphemeralResource) => _service.OpenEphemeralResource(new OpenEphemeralResource.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.RenewEphemeralResource) => _service.RenewEphemeralResource(new RenewEphemeralResource.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.CloseEphemeralResource) => _service.CloseEphemeralResource(new CloseEphemeralResource.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.ListResource) => _service.ListResource(new ListResource.Types.Request(), null, TestServerCallContext.Instance),
            nameof(TerraformProviderService.ValidateListResourceConfig) => _service.ValidateListResourceConfig(new ValidateListResourceConfig.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.PlanAction) => _service.PlanAction(new PlanAction.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.InvokeAction) => _service.InvokeAction(new InvokeAction.Types.Request(), null, TestServerCallContext.Instance),
            nameof(TerraformProviderService.ValidateActionConfig) => _service.ValidateActionConfig(new ValidateActionConfig.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.ValidateStateStoreConfig) => _service.ValidateStateStoreConfig(new ValidateStateStore.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.ConfigureStateStore) => _service.ConfigureStateStore(new ConfigureStateStore.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.ReadStateBytes) => _service.ReadStateBytes(new ReadStateBytes.Types.Request(), null, TestServerCallContext.Instance),
            nameof(TerraformProviderService.WriteStateBytes) => _service.WriteStateBytes(null, TestServerCallContext.Instance),
            nameof(TerraformProviderService.LockState) => _service.LockState(new LockState.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.UnlockState) => _service.UnlockState(new UnlockState.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.GetStates) => _service.GetStates(new GetStates.Types.Request(), TestServerCallContext.Instance),
            nameof(TerraformProviderService.DeleteState) => _service.DeleteState(new DeleteState.Types.Request(), TestServerCallContext.Instance),
            _ => throw new ArgumentOutOfRangeException(nameof(rpc), rpc, null),
        };
    }

    // What current Terraform sends, when the test asks for client capabilities.
    private ClientCapabilities CurrentClientCapabilities()
    {
        if (SendsClientCapabilities)
        {
            return new ClientCapabilities { DeferralAllowed = true, WriteOnlyAttributesAllowed = true };
        }

        return null;
    }

    private static DynamicValue ToDynamicValue(ProtocolTestObject value)
    {
        return new DynamicValue { Msgpack = ProtocolWire.Encode(value) };
    }

    private static ProtocolServerCapabilities ToCapabilities(ServerCapabilities capabilities)
    {
        if (capabilities is null)
        {
            return null;
        }

        return new ProtocolServerCapabilities(
            capabilities.PlanDestroy,
            capabilities.GetProviderSchemaOptional,
            capabilities.MoveResourceState,
            capabilities.GenerateResourceConfig);
    }

    private static ProtocolResponse ToResponse(RepeatedField<Diagnostic> diagnostics, params DynamicValue[] states)
    {
        return new ProtocolResponse(
            diagnostics.Select(diagnostic => diagnostic.Detail).ToList(),
            diagnostics.Where(diagnostic => diagnostic.Severity == Diagnostic.Types.Severity.Error).Select(diagnostic => diagnostic.Detail).ToList(),
            states
                .Where(state => state is not null)
                .Select(state => ProtocolWire.Decode(state.Msgpack))
                .Where(decoded => decoded is not null)
                .ToList())
        {
            Warnings = diagnostics
                .Where(diagnostic => diagnostic.Severity == Diagnostic.Types.Severity.Warning)
                .Select(diagnostic => new ProtocolWarning(diagnostic.Summary, diagnostic.Detail))
                .ToList(),
        };
    }
}
