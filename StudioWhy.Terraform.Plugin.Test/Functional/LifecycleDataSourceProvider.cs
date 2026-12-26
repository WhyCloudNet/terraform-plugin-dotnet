using System.Threading.Tasks;
using StudioWhy.Terraform.Plugin.ResourceProvider;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

/// <summary>
/// Reads <see cref="LifecycleDataSource"/> values from a <see cref="LifecycleStore"/>.
/// </summary>
public class LifecycleDataSourceProvider : IDataSourceProvider<LifecycleDataSource>
{
    private readonly LifecycleStore _store;

    public LifecycleDataSourceProvider(LifecycleStore store)
    {
        _store = store;
    }

    public Task<LifecycleDataSource> ReadAsync(LifecycleDataSource request)
    {
        LifecycleResource found = _store.Find(request.Id);
        if (found is null)
        {
            throw new TerraformResourceProviderException($"No resource with the id {request.Id} exists.");
        }

        return Task.FromResult(new LifecycleDataSource { Id = found.Id, Name = found.Name });
    }
}
