using System.Reflection;
using Grpc.Core;
using Microsoft.Extensions.Hosting;
using StudioWhy.Terraform.Plugin.ProviderConfig.Tfplugin6;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6;
using Tfplugin6;

namespace StudioWhy.Terraform.Plugin.Services.Tfplugin6;

class TerraformProviderService : Provider.ProviderBase
{
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ResourceRegistry _resourceRegistry;
    private readonly IServiceProvider _serviceProvider;
    private readonly ProviderConfigurationRegistry? _providerConfiguration;

    public TerraformProviderService(
        IHostApplicationLifetime lifetime,
        ResourceRegistry resourceRegistry,
        IServiceProvider serviceProvider,
        ProviderConfigurationRegistry? providerConfiguration = null)
    {
        _lifetime = lifetime;
        _resourceRegistry = resourceRegistry;
        _serviceProvider = serviceProvider;
        _providerConfiguration = providerConfiguration;
    }

    public override Task<ValidateProviderConfig.Types.Response> ValidateProviderConfig(ValidateProviderConfig.Types.Request request, ServerCallContext context)
    {
        var res = new ValidateProviderConfig.Types.Response { };
        return Task.FromResult(res);
    }

    public override async Task<ConfigureProvider.Types.Response> ConfigureProvider(ConfigureProvider.Types.Request request, ServerCallContext context)
    {
        if (_providerConfiguration == null)
        {
            return new ConfigureProvider.Types.Response { };
        }

        var configurationHostType = typeof(ProviderConfigurationHost<>).MakeGenericType(_providerConfiguration.ConfigurationType);
        var configurationHost = _serviceProvider.GetService(configurationHostType);
        return await RunProviderAsync(
            async () =>
            {
                await (Task)configurationHostType.GetMethod(nameof(ProviderConfigurationHost<object>.ConfigureAsync))!
                    .Invoke(configurationHost, new[] { request })!;
                return new ConfigureProvider.Types.Response { };
            },
            diagnostic => new ConfigureProvider.Types.Response { Diagnostics = { diagnostic } });
    }

    public override Task<GetMetadata.Types.Response> GetMetadata(GetMetadata.Types.Request request, ServerCallContext context)
    {
        var res = new GetMetadata.Types.Response { };
        return Task.FromResult(res);
    }

    public override Task<CallFunction.Types.Response> CallFunction(CallFunction.Types.Request request, ServerCallContext context)
    {
        var res = new CallFunction.Types.Response
        {
            Error = new FunctionError { Text = ProviderServiceMessages.UnsupportedRpcDetail(nameof(CallFunction)) },
        };
        return Task.FromResult(res);
    }

    public override Task<GetFunctions.Types.Response> GetFunctions(GetFunctions.Types.Request request, ServerCallContext context)
    {
        var res = new GetFunctions.Types.Response
        {
            Diagnostics = { UnsupportedRpcDiagnostic(nameof(GetFunctions)) },
        };
        return Task.FromResult(res);
    }

    public override Task<MoveResourceState.Types.Response> MoveResourceState(MoveResourceState.Types.Request request, ServerCallContext context)
    {
        var res = new MoveResourceState.Types.Response
        {
            Diagnostics = { UnsupportedRpcDiagnostic(nameof(MoveResourceState)) },
        };
        return Task.FromResult(res);
    }

    public override Task<GetProviderSchema.Types.Response> GetProviderSchema(GetProviderSchema.Types.Request request, ServerCallContext context)
    {
        var res = new GetProviderSchema.Types.Response
        {
            Provider = _providerConfiguration?.ConfigurationSchema ?? new Schema { Block = new Schema.Types.Block { } },
        };

        foreach (var schema in _resourceRegistry.Schemas)
        {
            res.ResourceSchemas.Add(schema.Key, schema.Value);
        }

        foreach (var schema in _resourceRegistry.DataSchemas)
        {
            res.DataSourceSchemas.Add(schema.Key, schema.Value);
        }

        return Task.FromResult(res);
    }

    public override Task<PlanResourceChange.Types.Response> PlanResourceChange(PlanResourceChange.Types.Request request, ServerCallContext context)
    {
        if (!_resourceRegistry.Types.TryGetValue(request.TypeName, out var resourceType))
        {
            return Task.FromResult(new PlanResourceChange.Types.Response
            {
                Diagnostics =
                    {
                        new Diagnostic { Detail = "Unknown type name." },
                    },
            });
        }

        var providerHostType = typeof(ResourceProviderHost<>).MakeGenericType(resourceType);
        var provider = _serviceProvider.GetService(providerHostType);
        return RunProviderAsync(
            () => (Task<PlanResourceChange.Types.Response>)providerHostType.GetMethod(nameof(ResourceProviderHost<object>.PlanResourceChange))!
                .Invoke(provider, new[] { request })!,
            diagnostic => new PlanResourceChange.Types.Response { Diagnostics = { diagnostic } });
    }

    public override Task<ApplyResourceChange.Types.Response> ApplyResourceChange(ApplyResourceChange.Types.Request request, ServerCallContext context)
    {
        if (!_resourceRegistry.Types.TryGetValue(request.TypeName, out var resourceType))
        {
            return Task.FromResult(new ApplyResourceChange.Types.Response
            {
                Diagnostics =
                    {
                        new Diagnostic { Detail = "Unknown type name." },
                    },
            });
        }

        var providerHostType = typeof(ResourceProviderHost<>).MakeGenericType(resourceType);
        var provider = _serviceProvider.GetService(providerHostType);
        return RunProviderAsync(
            () => (Task<ApplyResourceChange.Types.Response>)providerHostType.GetMethod(nameof(ResourceProviderHost<object>.ApplyResourceChange))!
                .Invoke(provider, new[] { request })!,
            diagnostic => new ApplyResourceChange.Types.Response { Diagnostics = { diagnostic } });
    }

    public override Task<UpgradeResourceState.Types.Response> UpgradeResourceState(UpgradeResourceState.Types.Request request, ServerCallContext context)
    {
        if (!_resourceRegistry.Types.TryGetValue(request.TypeName, out var resourceType))
        {
            return Task.FromResult(new UpgradeResourceState.Types.Response
            {
                Diagnostics =
                    {
                        new Diagnostic { Detail = "Unknown type name." },
                    },
            });
        }

        var providerHostType = typeof(ResourceProviderHost<>).MakeGenericType(resourceType);
        var provider = _serviceProvider.GetService(providerHostType);
        return RunProviderAsync(
            () => (Task<UpgradeResourceState.Types.Response>)providerHostType.GetMethod(nameof(ResourceProviderHost<object>.UpgradeResourceState))!
                .Invoke(provider, new[] { request })!,
            diagnostic => new UpgradeResourceState.Types.Response { Diagnostics = { diagnostic } });
    }

    public override Task<ReadResource.Types.Response> ReadResource(ReadResource.Types.Request request, ServerCallContext context)
    {
        if (!_resourceRegistry.Types.TryGetValue(request.TypeName, out var resourceType))
        {
            return Task.FromResult(new ReadResource.Types.Response
            {
                Diagnostics =
                    {
                        new Diagnostic { Detail = "Unknown type name." },
                    },
            });
        }

        var providerHostType = typeof(ResourceProviderHost<>).MakeGenericType(resourceType);
        var provider = _serviceProvider.GetService(providerHostType);
        return RunProviderAsync(
            () => (Task<ReadResource.Types.Response>)providerHostType.GetMethod(nameof(ResourceProviderHost<object>.ReadResource))!
                .Invoke(provider, new[] { request })!,
            diagnostic => new ReadResource.Types.Response { Diagnostics = { diagnostic } });
    }

    public override Task<ImportResourceState.Types.Response> ImportResourceState(ImportResourceState.Types.Request request, ServerCallContext context)
    {
        if (!_resourceRegistry.Types.TryGetValue(request.TypeName, out var resourceType))
        {
            return Task.FromResult(new ImportResourceState.Types.Response
            {
                Diagnostics =
                    {
                        new Diagnostic { Detail = "Unknown type name." },
                    },
            });
        }

        var providerHostType = typeof(ResourceProviderHost<>).MakeGenericType(resourceType);
        var provider = _serviceProvider.GetService(providerHostType);
        return RunProviderAsync(
            () => (Task<ImportResourceState.Types.Response>)providerHostType.GetMethod(nameof(ResourceProviderHost<object>.ImportResourceState))!
                .Invoke(provider, new[] { request })!,
            diagnostic => new ImportResourceState.Types.Response { Diagnostics = { diagnostic } });
    }

    public override Task<StopProvider.Types.Response> StopProvider(StopProvider.Types.Request request, ServerCallContext context)
    {
        _lifetime.StopApplication();
        _lifetime.ApplicationStopped.WaitHandle.WaitOne();
        return Task.FromResult(new StopProvider.Types.Response());
    }

    public override Task<ValidateDataResourceConfig.Types.Response> ValidateDataResourceConfig(ValidateDataResourceConfig.Types.Request request, ServerCallContext context)
    {
        return Task.FromResult(new ValidateDataResourceConfig.Types.Response());
    }

    public override Task<ValidateResourceConfig.Types.Response> ValidateResourceConfig(ValidateResourceConfig.Types.Request request, ServerCallContext context)
    {
        return Task.FromResult(new ValidateResourceConfig.Types.Response());
    }

    public override Task<ReadDataSource.Types.Response> ReadDataSource(ReadDataSource.Types.Request request, ServerCallContext context)
    {
        if (!_resourceRegistry.DataTypes.TryGetValue(request.TypeName, out var resourceType))
        {
            return Task.FromResult(new ReadDataSource.Types.Response
            {
                Diagnostics =
                    {
                        new Diagnostic { Detail = "Unknown type name." },
                    },
            });
        }

        var providerHostType = typeof(DataSourceProviderHost<>).MakeGenericType(resourceType);
        var provider = _serviceProvider.GetService(providerHostType);
        return RunProviderAsync(
            () => (Task<ReadDataSource.Types.Response>)providerHostType.GetMethod(nameof(DataSourceProviderHost<object>.ReadDataSource))!
                .Invoke(provider, new[] { request })!,
            diagnostic => new ReadDataSource.Types.Response { Diagnostics = { diagnostic } });
    }

    private static async Task<TResponse> RunProviderAsync<TResponse>(Func<Task<TResponse>> call, Func<Diagnostic, TResponse> createFailedResponse)
    {
        try
        {
            return await call();
        }
        catch (TargetInvocationException exception) when (exception.InnerException is TerraformResourceProviderException providerException)
        {
            // The host is invoked by reflection, so a provider that throws before its first await arrives wrapped.
            return createFailedResponse(ToDiagnostic(providerException));
        }
        catch (TerraformResourceProviderException providerException)
        {
            return createFailedResponse(ToDiagnostic(providerException));
        }
    }

    private static Diagnostic UnsupportedRpcDiagnostic(string rpc)
    {
        return new Diagnostic
        {
            Severity = Diagnostic.Types.Severity.Error,
            Summary = ProviderServiceMessages.UnsupportedRpcSummary,
            Detail = ProviderServiceMessages.UnsupportedRpcDetail(rpc),
        };
    }

    private static Diagnostic ToDiagnostic(TerraformResourceProviderException exception)
    {
        return new Diagnostic
        {
            Severity = Diagnostic.Types.Severity.Error,
            Summary = ProviderServiceMessages.ProviderFailureSummary,
            Detail = exception.Message,
        };
    }
}
