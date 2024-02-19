using System.Reflection;

namespace StudioWhy.Terraform.Plugin.Schemas.Attributes;

public interface ITerraformAttributeResolver
{
    bool ShouldIgnore(PropertyInfo property);

    string GetKey(PropertyInfo property);

    string? GetDescription(PropertyInfo property);

    bool IsRequired(PropertyInfo property);

    bool IsComputed(PropertyInfo property);

    bool? IsOptional(PropertyInfo property);
}
