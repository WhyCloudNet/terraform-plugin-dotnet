using System.Collections.Concurrent;
using StudioWhy.Terraform.Plugin.ResourceProvider;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

/// <summary>
/// An in-memory stand-in for the remote system that the lifecycle test provider manages. A test can change it
/// directly to simulate a change made outside Terraform.
/// </summary>
public class LifecycleStore
{
    private readonly ConcurrentDictionary<string, LifecycleResource> _resources = new ConcurrentDictionary<string, LifecycleResource>();

    /// <summary>
    /// Gets or sets the warning that <see cref="LifecycleResourceProvider.DeleteAsync"/> reports. Null means it reports none.
    /// </summary>
    public ProviderWarning DeleteWarning { get; set; }

    /// <summary>
    /// Gets the plans that the provider has made, oldest first.
    /// </summary>
    public ConcurrentQueue<LifecyclePlanRecord> PlanRecords { get; } = new ConcurrentQueue<LifecyclePlanRecord>();

    public void Save(LifecycleResource resource)
    {
        _resources[resource.Id] = Copy(resource);
    }

    public LifecycleResource Find(string id)
    {
        if (id is not null && _resources.TryGetValue(id, out LifecycleResource found))
        {
            return Copy(found);
        }

        return null;
    }

    public bool Remove(string id)
    {
        return _resources.TryRemove(id, out LifecycleResource _);
    }

    private static LifecycleResource Copy(LifecycleResource resource)
    {
        return new LifecycleResource
        {
            Id = resource.Id,
            Name = resource.Name,
            Size = resource.Size,
            Secret = resource.Secret,
            Region = resource.Region,
            Triggers = resource.Triggers,
            Label = resource.Label,
        };
    }
}
