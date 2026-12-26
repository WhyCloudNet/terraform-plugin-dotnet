using System.Linq.Expressions;
using System.Reflection;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;

namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// What Terraform sent with a plan request besides the prior and the proposed state: the configuration of the resource.
/// The proposed state is built from the configuration and the prior state, so it cannot tell an attribute the user left unset
/// from one that has the prior value. The configuration can.
/// </summary>
/// <typeparam name="T">The resource type.</typeparam>
public sealed class PlanContext<T>
{
    private readonly Lazy<T> _config;
    private readonly Lazy<IReadOnlyDictionary<string, ConfigValueState>> _states;
    private readonly ITerraformAttributeResolver _attributeResolver;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlanContext{T}"/> class from values that are already known, for example in a test of a provider.
    /// </summary>
    /// <param name="config">The configuration. An attribute that is null or unknown in the configuration is null here.</param>
    /// <param name="states">The state of each configuration attribute, by Terraform attribute name.</param>
    /// <param name="attributeResolver">Gives the Terraform attribute name of a property. Null uses the default resolver.</param>
    public PlanContext(T config, IReadOnlyDictionary<string, ConfigValueState> states, ITerraformAttributeResolver? attributeResolver = null)
        : this(() => config, () => states, attributeResolver)
    {
    }

    internal PlanContext(Func<T> config, Func<IReadOnlyDictionary<string, ConfigValueState>> states, ITerraformAttributeResolver? attributeResolver)
    {
        _config = new Lazy<T>(config);
        _states = new Lazy<IReadOnlyDictionary<string, ConfigValueState>>(states);
        _attributeResolver = attributeResolver ?? new TerraformAttributeResolver();
    }

    /// <summary>
    /// Gets the Terraform configuration of the resource. An attribute that is null in the configuration is null here, and so is one that is unknown:
    /// use <see cref="GetConfigValueState(string)"/> to tell them apart.
    /// The configuration is read when this property is first used, so a provider that does not use it is not affected by it.
    /// </summary>
    public T Config => _config.Value;

    /// <summary>
    /// Gets whether the configuration leaves an attribute null, sets it to a known value, or sets it to a value that is unknown until the apply.
    /// </summary>
    /// <param name="attributeName">The Terraform name of a top-level attribute of the resource.</param>
    /// <returns>The state of the attribute in the configuration. An attribute that the configuration does not mention is <see cref="ConfigValueState.Null"/>.</returns>
    /// <exception cref="ArgumentException">The resource has no attribute with that name.</exception>
    public ConfigValueState GetConfigValueState(string attributeName)
    {
        if (_states.Value.TryGetValue(attributeName, out ConfigValueState state))
        {
            return state;
        }

        if (IsAttributeOfResource(attributeName))
        {
            // The configuration does not mention it, which is the same as leaving it unset.
            return ConfigValueState.Null;
        }

        throw new ArgumentException($"The resource has no attribute named {attributeName}.", nameof(attributeName));
    }

    /// <summary>
    /// Gets whether the configuration leaves an attribute null, sets it to a known value, or sets it to a value that is unknown until the apply.
    /// </summary>
    /// <typeparam name="TValue">The type of the property.</typeparam>
    /// <param name="property">A property of the resource type, such as <c>resource => resource.Version</c>.</param>
    /// <returns>The state of the attribute in the configuration.</returns>
    public ConfigValueState GetConfigValueState<TValue>(Expression<Func<T, TValue>> property)
    {
        Expression body = property.Body;
        if (body is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } conversion)
        {
            body = conversion.Operand;
        }

        if (body is MemberExpression { Member: PropertyInfo propertyInfo, Expression: ParameterExpression })
        {
            return GetConfigValueState(_attributeResolver.GetKey(propertyInfo));
        }

        throw new ArgumentException("The expression must select a property of the resource, such as resource => resource.Name.", nameof(property));
    }

    private bool IsAttributeOfResource(string attributeName)
    {
        return typeof(T)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => !_attributeResolver.ShouldIgnore(property))
            .Any(property => _attributeResolver.GetKey(property) == attributeName);
    }
}
