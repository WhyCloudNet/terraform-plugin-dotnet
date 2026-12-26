using System.Reflection;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Types;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// Finds the attributes of a resource that are marked as requiring a replace and whose planned value differs from the prior state.
/// The tfplugin5 and tfplugin6 hosts send the result as <c>requires_replace</c>.
/// </summary>
/// <typeparam name="T">The resource type.</typeparam>
internal sealed class RequiresReplaceDetector<T>
{
    private readonly List<ReplaceAttribute> _attributes = new List<ReplaceAttribute>();
    private readonly WireValueComparer _comparer;

    /// <summary>
    /// Initializes a new instance of the <see cref="RequiresReplaceDetector{T}"/> class.
    /// </summary>
    /// <param name="attributeResolver">Finds the marked attributes and their keys.</param>
    /// <param name="serializer">Writes the values the way the host does.</param>
    /// <param name="typeBuilder">Gives the Terraform type of each attribute, which tells a set from a list. Null uses the default builder.</param>
    public RequiresReplaceDetector(ITerraformAttributeResolver attributeResolver, IDynamicValueSerializer serializer, ITerraformTypeBuilder? typeBuilder = null)
    {
        ITerraformTypeBuilder schemaTypes = typeBuilder ?? new StudioWhy.Terraform.Plugin.Schemas.Types.Tfplugin6.TerraformTypeBuilder();
        _comparer = new WireValueComparer(serializer);
        foreach (PropertyInfo property in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!attributeResolver.ShouldIgnore(property) && attributeResolver.IsRequiresReplace(property))
            {
                TerraformType? terraformType = TerraformTypeOf(schemaTypes, attributeResolver, property);
                _attributes.Add(new ReplaceAttribute(attributeResolver.GetKey(property), property, terraformType));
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

        foreach (ReplaceAttribute attribute in _attributes)
        {
            object? priorValue = attribute.Property.GetValue(prior);
            object? plannedValue = attribute.Property.GetValue(planned);
            if (!_comparer.AreEqual(attribute.Property.PropertyType, attribute.TerraformType, priorValue, plannedValue))
            {
                names.Add(attribute.Key);
            }
        }

        return names;
    }

    private static TerraformType? TerraformTypeOf(ITerraformTypeBuilder typeBuilder, ITerraformAttributeResolver attributeResolver, PropertyInfo property)
    {
        try
        {
            // The same type the schema builder sends to Terraform for this attribute.
            return typeBuilder.GetTerraformType(attributeResolver.GetTerraformTypeOverride(property) ?? property.PropertyType);
        }
        catch (InvalidOperationException)
        {
            // The type has no Terraform type of its own; its arrays then compare in order.
            return null;
        }
    }

    private sealed record ReplaceAttribute(string Key, PropertyInfo Property, TerraformType? TerraformType);
}
