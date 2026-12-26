using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using StudioWhy.Terraform.Plugin.ResourceProvider;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

/// <summary>
/// A resource provider that keeps its resources in a <see cref="LifecycleStore"/>.
/// </summary>
public class LifecycleResourceProvider : IResourceProvider<LifecycleResource>
{
    private readonly LifecycleStore _store;

    public LifecycleResourceProvider(LifecycleStore store)
    {
        _store = store;
    }

    public static string LabelFor(string name)
    {
        return $"label-{name}";
    }

    public Task<LifecycleResource> PlanAsync(LifecycleResource prior, LifecycleResource proposed)
    {
        if (prior is null || prior.Name != proposed.Name)
        {
            // The label follows the name, so it is only known after the apply.
            proposed.Label = null;
        }

        return Task.FromResult(proposed);
    }

    public Task<LifecycleResource> PlanAsync(LifecycleResource prior, LifecycleResource proposed, PlanContext<LifecycleResource> context)
    {
        ConfigValueState labelState = context.GetConfigValueState(resource => resource.Label);
        _store.PlanRecords.Enqueue(new LifecyclePlanRecord(proposed.Name, prior?.Label, proposed.Label, context.Config.Label, labelState));

        if (labelState == ConfigValueState.Known)
        {
            // The user chose the label, so the plan keeps it.
            return Task.FromResult(proposed);
        }

        return PlanAsync(prior, proposed);
    }

    public Task<LifecycleResource> CreateAsync(LifecycleResource planned)
    {
        planned.Id = Guid.NewGuid().ToString();
        planned.Label ??= LabelFor(planned.Name);
        _store.Save(planned);
        return Task.FromResult(planned);
    }

    public Task<LifecycleResource> ReadAsync(LifecycleResource resource)
    {
        return Task.FromResult(_store.Find(resource.Id));
    }

    public Task<LifecycleResource> UpdateAsync(LifecycleResource prior, LifecycleResource planned)
    {
        planned.Id = prior.Id;
        planned.Label ??= LabelFor(planned.Name);
        _store.Save(planned);
        return Task.FromResult(planned);
    }

    public Task DeleteAsync(LifecycleResource resource)
    {
        _store.Remove(resource.Id);
        if (_store.DeleteWarning is not null)
        {
            ProviderWarnings.Add(_store.DeleteWarning.Summary, _store.DeleteWarning.Detail);
        }

        return Task.CompletedTask;
    }

    public Task<IList<LifecycleResource>> ImportAsync(string id)
    {
        LifecycleResource found = _store.Find(id);
        if (found is null)
        {
            throw new TerraformResourceProviderException($"No resource with the id {id} exists.");
        }

        return Task.FromResult<IList<LifecycleResource>>(new List<LifecycleResource> { found });
    }
}
