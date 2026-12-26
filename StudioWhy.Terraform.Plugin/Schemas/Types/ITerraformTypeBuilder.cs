using System.Reflection;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;

namespace StudioWhy.Terraform.Plugin.Schemas.Types;

public interface ITerraformTypeBuilder
{
    TerraformType GetTerraformType(Type t);

    public static bool IsRequiredAttribute(PropertyInfo property)
    {
        return property.GetCustomAttribute<RequiredAttribute>() != null ||
            (property.PropertyType.IsValueType && Nullable.GetUnderlyingType(property.PropertyType) == null);
    }
}
