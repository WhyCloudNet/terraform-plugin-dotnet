using System.Reflection;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Schemas.Attributes;

public interface ITerraformAttributeResolver
{
    long? GetSchemaVersion(Type type);

    bool ShouldIgnore(PropertyInfo property);

    string GetKey(PropertyInfo property);

    string? GetDescription(PropertyInfo property);

    bool IsRequired(PropertyInfo property);

    bool IsComputed(PropertyInfo property);

    bool? IsOptional(PropertyInfo property);

    bool IsSensitive(PropertyInfo property);

    bool IsDeprecated(PropertyInfo property);

    /// <summary>
    /// Gets whether a changed value of the attribute forces Terraform to replace the resource.
    /// A resolver written before this member existed gets this default, which reads <see cref="RequiresReplaceAttribute"/>.
    /// </summary>
    /// <param name="property">The property of the resource type.</param>
    /// <returns>True when the attribute requires a replace.</returns>
    bool IsRequiresReplace(PropertyInfo property)
    {
        return property.GetCustomAttribute<RequiresReplaceAttribute>() is not null;
    }

    Type? GetTerraformTypeOverride(PropertyInfo property);
}
