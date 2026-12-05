using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Test.Services;
using Tfplugin6;
using ConfigurationHost = StudioWhy.Terraform.Plugin.ProviderConfig.Tfplugin6.ProviderConfigurationHost<StudioWhy.Terraform.Plugin.Test.Services.ProtocolTestObject>;
using DataSourceHost = StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.DataSourceProviderHost<StudioWhy.Terraform.Plugin.Test.Services.ProtocolTestObject>;
using ResourceHost = StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6.ResourceProviderHost<StudioWhy.Terraform.Plugin.Test.Services.ProtocolTestObject>;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

internal sealed class Tfplugin6HostHarness : IHostHarness
{
    private readonly ResourceHost _resourceHost;
    private readonly DataSourceHost _dataSourceHost;
    private readonly ConfigurationHost _configurationHost;

    public Tfplugin6HostHarness(FakeProviderBackend backend)
    {
        Backend = backend;
        IDynamicValueSerializer serializer = new DefaultDynamicValueSerializer();
        _resourceHost = new ResourceHost(backend, backend, serializer);
        _dataSourceHost = new DataSourceHost(backend, serializer);
        _configurationHost = new ConfigurationHost(backend, serializer);
    }

    public FakeProviderBackend Backend { get; }

    public async Task<ProtocolTestObject> ReadResourceAsync(WirePayload current)
    {
        ReadResource.Types.Response response = await _resourceHost.ReadResource(new ReadResource.Types.Request { CurrentState = ToDynamicValue(current) });
        return Decode(response.NewState);
    }

    public async Task<ProtocolTestObject> ApplyResourceChangeAsync(WirePayload prior, WirePayload planned)
    {
        ApplyResourceChange.Types.Response response = await _resourceHost.ApplyResourceChange(
            new ApplyResourceChange.Types.Request { PriorState = ToDynamicValue(prior), PlannedState = ToDynamicValue(planned) });
        return Decode(response.NewState);
    }

    public async Task<IReadOnlyList<ImportedState>> ImportResourceStateAsync(string typeName, string id)
    {
        ImportResourceState.Types.Response response = await _resourceHost.ImportResourceState(new ImportResourceState.Types.Request { TypeName = typeName, Id = id });
        return response.ImportedResources.Select(imported => new ImportedState(imported.TypeName, Decode(imported.State))).ToList();
    }

    public async Task<ProtocolTestObject> ReadDataSourceAsync(WirePayload config)
    {
        ReadDataSource.Types.Response response = await _dataSourceHost.ReadDataSource(new ReadDataSource.Types.Request { Config = ToDynamicValue(config) });
        return Decode(response.State);
    }

    public Task ConfigureProviderAsync(WirePayload config)
    {
        return _configurationHost.ConfigureAsync(new ConfigureProvider.Types.Request { Config = ToDynamicValue(config) });
    }

    private static DynamicValue ToDynamicValue(WirePayload payload)
    {
        return new DynamicValue { Msgpack = payload.Msgpack, Json = payload.Json };
    }

    private static ProtocolTestObject Decode(DynamicValue state)
    {
        return state is null ? null : ProtocolWire.Decode(state.Msgpack);
    }
}
