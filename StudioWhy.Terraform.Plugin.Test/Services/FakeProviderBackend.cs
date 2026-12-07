using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using StudioWhy.Terraform.Plugin.ProviderConfig;
using StudioWhy.Terraform.Plugin.ResourceProvider;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// Stands in for the resource provider, data source provider, upgrader and configurator a provider author writes.
/// </summary>
internal sealed class FakeProviderBackend :
    IResourceProvider<ProtocolTestObject>,
    IDataSourceProvider<ProtocolTestObject>,
    IResourceUpgrader<ProtocolTestObject>,
    IProviderConfigurator<ProtocolTestObject>
{
    /// <summary>
    /// Gets or sets the exception every call throws. Null means the calls succeed.
    /// </summary>
    public Exception Failure { get; set; }

    /// <summary>
    /// Gets or sets whether a failure is thrown by the call itself, as a provider that is not asynchronous does, instead of faulting the returned task.
    /// </summary>
    public bool FailureIsThrownByTheCall { get; set; }

    /// <summary>
    /// Gets or sets whether <see cref="ReadAsync(ProtocolTestObject)"/> reports the resource as gone.
    /// </summary>
    public bool ResourceIsGone { get; set; }

    /// <summary>
    /// Gets or sets whether the data source <see cref="IDataSourceProvider{T}.ReadAsync(T)"/> reports nothing found.
    /// </summary>
    public bool DataSourceIsEmpty { get; set; }

    /// <summary>
    /// Gets or sets the resources <see cref="ImportAsync(string)"/> returns. Null means one resource that carries the imported id.
    /// </summary>
    public IList<ProtocolTestObject> ImportResult { get; set; }

    /// <summary>
    /// Gets the warnings every create, read, update and delete call reports before it completes.
    /// </summary>
    public List<ProviderWarning> WarningsToReport { get; } = new List<ProviderWarning>();

    public List<ProtocolTestObject> Deleted { get; } = new List<ProtocolTestObject>();

    public ProtocolTestObject Configured { get; private set; }

    public long UpgradedFromVersion { get; private set; }

    public string UpgradedFromJson { get; private set; }

    public Task<ProtocolTestObject> PlanAsync(ProtocolTestObject prior, ProtocolTestObject proposed)
    {
        return Complete(new ProtocolTestObject { Name = ProtocolTestData.PlannedName });
    }

    public Task<ProtocolTestObject> CreateAsync(ProtocolTestObject planned)
    {
        ReportWarnings();
        return Complete(new ProtocolTestObject { Id = ProtocolTestData.GeneratedId, Name = planned.Name });
    }

    public Task<ProtocolTestObject> ReadAsync(ProtocolTestObject resource)
    {
        ReportWarnings();
        return Complete(ResourceIsGone ? null : resource);
    }

    public Task<ProtocolTestObject> UpdateAsync(ProtocolTestObject prior, ProtocolTestObject planned)
    {
        ReportWarnings();
        return Complete(new ProtocolTestObject { Id = prior.Id, Name = planned.Name });
    }

    public Task DeleteAsync(ProtocolTestObject resource)
    {
        Deleted.Add(resource);
        ReportWarnings();
        return Complete();
    }

    public Task<IList<ProtocolTestObject>> ImportAsync(string id)
    {
        IList<ProtocolTestObject> imported = ImportResult ?? new List<ProtocolTestObject> { new ProtocolTestObject { Id = id } };
        return Complete(imported);
    }

    Task<ProtocolTestObject> IDataSourceProvider<ProtocolTestObject>.ReadAsync(ProtocolTestObject request)
    {
        return Complete(DataSourceIsEmpty ? null : new ProtocolTestObject { Id = ProtocolTestData.GeneratedId, Name = request.Name });
    }

    public Task<ProtocolTestObject> UpgradeResourceStateAsync(long schemaVersion, ReadOnlyMemory<byte> json)
    {
        UpgradedFromVersion = schemaVersion;
        UpgradedFromJson = Encoding.UTF8.GetString(json.Span);
        return Complete(new ProtocolTestObject { Name = ProtocolTestData.UpgradedName });
    }

    public Task ConfigureAsync(ProtocolTestObject config)
    {
        Configured = config;
        return Complete();
    }

    private void ReportWarnings()
    {
        foreach (ProviderWarning warning in WarningsToReport)
        {
            ProviderWarnings.Add(warning.Summary, warning.Detail);
        }
    }

    /// <summary>
    /// Completes the way an asynchronous provider does: a failure is a faulted task, unless <see cref="FailureIsThrownByTheCall"/> is set.
    /// </summary>
    private Task<T> Complete<T>(T result)
    {
        if (Failure is null)
        {
            return Task.FromResult(result);
        }

        ThrowIfTheCallThrows();
        return Task.FromException<T>(Failure);
    }

    private Task Complete()
    {
        if (Failure is null)
        {
            return Task.CompletedTask;
        }

        ThrowIfTheCallThrows();
        return Task.FromException(Failure);
    }

    private void ThrowIfTheCallThrows()
    {
        if (FailureIsThrownByTheCall)
        {
            throw Failure;
        }
    }
}
