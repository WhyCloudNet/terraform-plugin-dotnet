using System.Reflection;
using StudioWhy.Terraform.Plugin.Schemas.Types;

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

    TerraformType? GetTerraformTypeOverride(PropertyInfo property);
}
