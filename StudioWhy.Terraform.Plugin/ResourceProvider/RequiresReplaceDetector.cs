using System.Reflection;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// Finds the attributes of a resource that are marked as requiring a replace and whose planned value differs from the prior state.
/// The tfplugin5 and tfplugin6 hosts send the result as <c>requires_replace</c>.
/// </summary>
/// <typeparam name="T">The resource type.</typeparam>
internal sealed class RequiresReplaceDetector<T>
{
    private readonly List<KeyValuePair<string, PropertyInfo>> _attributes = new List<KeyValuePair<string, PropertyInfo>>();
    private readonly WireValueComparer _comparer;

    public RequiresReplaceDetector(ITerraformAttributeResolver attributeResolver, IDynamicValueSerializer serializer)
    {
        _comparer = new WireValueComparer(serializer);
        foreach (PropertyInfo property in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!attributeResolver.ShouldIgnore(property) && attributeResolver.IsRequiresReplace(property))
            {
                _attributes.Add(new KeyValuePair<string, PropertyInfo>(attributeResolver.GetKey(property), property));
            }
        }
    }

    /// <summary>
    /// Gets the names of the attributes that force a replace. A create has no prior state and a destroy has no planned state, so neither forces one.
    /// </summary>
    /// <param name="prior">The prior state, or null.</param>
    /// <param name="planned">The planned state, or null.</param>
    /// <returns>The attribute names, in the order of the properties.</returns>
    public IReadOnlyList<string> GetAttributesToReplace(T? prior, T? planned)
    {
        List<string> names = new List<string>();
        if (prior is null || planned is null)
        {
            return names;
        }

        foreach (KeyValuePair<string, PropertyInfo> attribute in _attributes)
        {
            object? priorValue = attribute.Value.GetValue(prior);
            object? plannedValue = attribute.Value.GetValue(planned);
            if (!_comparer.AreEqual(attribute.Value.PropertyType, priorValue, plannedValue))
            {
                names.Add(attribute.Key);
            }
        }

        return names;
    }
}
