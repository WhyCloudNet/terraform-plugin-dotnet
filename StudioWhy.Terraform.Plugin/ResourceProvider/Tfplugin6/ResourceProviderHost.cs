using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Types;
using StudioWhy.Terraform.Plugin.Serialization;
using Tfplugin6;

namespace StudioWhy.Terraform.Plugin.ResourceProvider.Tfplugin6;

class ResourceProviderHost<T>
{
    private readonly IResourceProvider<T> _resourceProvider;
    private readonly IResourceUpgrader<T> _resourceUpgrader;
    private readonly IDynamicValueSerializer _serializer;
    private readonly RequiresReplaceDetector<T> _requiresReplace;
    private readonly ITerraformAttributeResolver _attributeResolver;

    public ResourceProviderHost(
        IResourceProvider<T> resourceProvider,
        IResourceUpgrader<T> resourceUpgrader,
        IDynamicValueSerializer serializer,
        ITerraformAttributeResolver? attributeResolver = null,
        ITerraformTypeBuilder? typeBuilder = null)
    {
        _resourceProvider = resourceProvider;
        _resourceUpgrader = resourceUpgrader;
        _serializer = serializer;
        _attributeResolver = attributeResolver ?? new TerraformAttributeResolver();
        _requiresReplace = new RequiresReplaceDetector<T>(_attributeResolver, serializer, typeBuilder);
    }

    public async Task<UpgradeResourceState.Types.Response> UpgradeResourceState(UpgradeResourceState.Types.Request request)
    {
        var upgraded = await _resourceUpgrader.UpgradeResourceStateAsync(request.Version, request.RawState.Json.Memory);

        // The upgraded state is stored as it is, so it has no unknown values: a computed value that is null stays null.
        // Only a plan may hold unknown values; every other state a host returns goes through the same method.
        DynamicValue upgradedSerialized = SerializeDynamicValueWithoutUnknowns(upgraded);

        return new UpgradeResourceState.Types.Response
        {
            UpgradedState = upgradedSerialized,
        };
    }

    public async Task<ReadResource.Types.Response> ReadResource(ReadResource.Types.Request request)
    {
        using ProviderWarningScope warnings = ProviderWarnings.BeginScope();
        var current = DeserializeDynamicValue(request.CurrentState);

        var read = await _resourceProvider.ReadAsync(current);

        // A read state is stored as it is, so a computed value that is null stays null.
        var readSerialized = read is null ? null : SerializeDynamicValueWithoutUnknowns(read);

        ReadResource.Types.Response response = new ReadResource.Types.Response
        {
            NewState = readSerialized,
        };
        response.Diagnostics.AddRange(ToWarningDiagnostics(warnings));
        return response;
    }

    public async Task<PlanResourceChange.Types.Response> PlanResourceChange(PlanResourceChange.Types.Request request)
    {
        var prior = DeserializeDynamicValue(request.PriorState);
        var proposed = DeserializeDynamicValue(request.ProposedNewState);

        PlanContext<T> context = PlanContextFactory.Create<T>(
            request.Config?.Msgpack.Memory ?? ReadOnlyMemory<byte>.Empty,
            request.Config?.Json.Memory ?? ReadOnlyMemory<byte>.Empty,
            _serializer,
            _attributeResolver);

        var planned = await _resourceProvider.PlanAsync(prior, proposed, context);
        var plannedSerialized = SerializeDynamicValue(planned);

        PlanResourceChange.Types.Response response = new PlanResourceChange.Types.Response
        {
            PlannedState = plannedSerialized,
        };
        foreach (string attributeName in _requiresReplace.GetAttributesToReplace(prior, planned))
        {
            AttributePath path = new AttributePath();
            path.Steps.Add(new AttributePath.Types.Step { AttributeName = attributeName });
            response.RequiresReplace.Add(path);
        }

        return response;
    }

    public async Task<ApplyResourceChange.Types.Response> ApplyResourceChange(ApplyResourceChange.Types.Request request)
    {
        using ProviderWarningScope warnings = ProviderWarnings.BeginScope();
        var prior = DeserializeDynamicValue(request.PriorState);
        var planned = DeserializeDynamicValue(request.PlannedState);

        ApplyResourceChange.Types.Response response = new ApplyResourceChange.Types.Response();
        if (planned == null)
        {
            // Delete
            await _resourceProvider.DeleteAsync(prior);
        }
        else if (prior == null)
        {
            // Create
            var created = await _resourceProvider.CreateAsync(planned);

            // Every value must be known after an apply, so a computed value that is still null is stored as null.
            response.NewState = SerializeDynamicValueWithoutUnknowns(created);
        }
        else
        {
            // Update
            var updated = await _resourceProvider.UpdateAsync(prior, planned);
            response.NewState = SerializeDynamicValueWithoutUnknowns(updated);
        }

        response.Diagnostics.AddRange(ToWarningDiagnostics(warnings));
        return response;
    }

    public async Task<ImportResourceState.Types.Response> ImportResourceState(ImportResourceState.Types.Request request)
    {
        var imported = await _resourceProvider.ImportAsync(request.Id);

        var response = new ImportResourceState.Types.Response();
        response.ImportedResources.AddRange(imported.Select(resource => new ImportResourceState.Types.ImportedResource
        {
            TypeName = request.TypeName,
            State = SerializeDynamicValueWithoutUnknowns(resource),
        }));

        return response;
    }

    private static IEnumerable<Diagnostic> ToWarningDiagnostics(ProviderWarningScope warnings)
    {
        return warnings.Warnings.Select(warning => new Diagnostic
        {
            Severity = Diagnostic.Types.Severity.Warning,
            Summary = warning.Summary,
            Detail = warning.Detail ?? string.Empty,
        });
    }

    private T DeserializeDynamicValue(DynamicValue value)
    {
        if (!value.Msgpack.IsEmpty)
        {
            return _serializer.DeserializeMsgPack<T>(value.Msgpack.Memory);
        }

        if (!value.Json.IsEmpty)
        {
            return _serializer.DeserializeJson<T>(value.Json.Memory);
        }

        throw new ArgumentException("Either MessagePack or Json must be non-empty.", nameof(value));
    }

    private DynamicValue SerializeDynamicValueWithoutUnknowns(T value)
    {
        byte[] state = UnknownValueRemover.ReplaceWithNull(_serializer.SerializeMsgPack(value));
        return new DynamicValue { Msgpack = Google.Protobuf.ByteString.CopyFrom(state) };
    }

    private DynamicValue SerializeDynamicValue(T value)
    {
        return new DynamicValue { Msgpack = Google.Protobuf.ByteString.CopyFrom(_serializer.SerializeMsgPack(value)) };
    }
}
