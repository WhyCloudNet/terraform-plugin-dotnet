namespace StudioWhy.Terraform.Plugin.ResourceProvider;

public interface IResourceProvider<T>
{
    Task<T> PlanAsync(T? prior, T proposed);

    /// <summary>
    /// Plans a change, with the Terraform configuration in <paramref name="context"/>. The host calls this overload.
    /// A provider that needs to know which attributes the user left unset implements it; the default calls
    /// <see cref="PlanAsync(T, T)"/>, so a provider written before this overload existed works unchanged.
    /// A provider that implements this overload still implements the two-argument one, which the host does not call then.
    /// </summary>
    /// <param name="prior">The prior state, or null when the resource is new.</param>
    /// <param name="proposed">The state Terraform proposes: the configuration merged with the prior state.</param>
    /// <param name="context">The configuration of the resource.</param>
    /// <returns>The planned state.</returns>
    Task<T> PlanAsync(T? prior, T proposed, PlanContext<T> context)
    {
        return PlanAsync(prior, proposed);
    }

    Task<T> CreateAsync(T planned);

    Task<T?> ReadAsync(T resource);

    Task<T> UpdateAsync(T? prior, T planned);

    Task DeleteAsync(T resource);

    Task<IList<T>> ImportAsync(string id);
}
