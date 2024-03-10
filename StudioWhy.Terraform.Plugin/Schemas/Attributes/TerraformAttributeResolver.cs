using System.ComponentModel;
using System.Reflection;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Schemas.Types;

namespace StudioWhy.Terraform.Plugin.Schemas.Attributes;

public sealed class TerraformAttributeResolver : ITerraformAttributeResolver
{
    public long? GetSchemaVersion(Type type)
    {
        SchemaVersionAttribute? schemaVersionAttribute = type.GetCustomAttribute<SchemaVersionAttribute>();
        return schemaVersionAttribute?.SchemaVersion;
    }

    public string GetKey(PropertyInfo property)
    {
        return property.GetCustomAttribute<KeyAttribute>()?.StringKey ?? throw new InvalidOperationException($"Missing {nameof(KeyAttribute)} on {property.Name} in {property.DeclaringType?.Name}.");
    }

    public string? GetDescription(PropertyInfo property)
    {
        return property.GetCustomAttribute<DescriptionAttribute>()?.Description;
    }

    public bool IsComputed(PropertyInfo property)
    {
        return property.GetCustomAttribute<ComputedAttribute>() is not null;
    }

    public bool? IsOptional(PropertyInfo property)
    {
        return null;
    }

    public bool IsRequired(PropertyInfo property)
    {
        return ITerraformTypeBuilder.IsRequiredAttribute(property);
    }

    public bool ShouldIgnore(PropertyInfo property)
    {
        return property.GetCustomAttribute<IgnoreMemberAttribute>() is not null;
    }

    public bool IsSensitive(PropertyInfo property)
    {
        return property.GetCustomAttribute<SensitiveAttribute>() is not null;
    }

    public bool IsDeprecated(PropertyInfo property)
    {
        return property.GetCustomAttribute<ObsoleteAttribute>() is not null;
    }

    public TerraformType? GetTerraformTypeOverride(PropertyInfo property)
    {
        return property.GetCustomAttribute<TerraformTypeOverrideAttribute>()?.TerraformType.ToTerraformType() ??
            property.PropertyType.GetCustomAttribute<TerraformTypeOverrideAttribute>()?.TerraformType.ToTerraformType();
    }
}
