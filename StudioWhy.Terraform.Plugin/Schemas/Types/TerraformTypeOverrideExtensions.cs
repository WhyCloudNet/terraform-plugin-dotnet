using StudioWhy.Terraform.Plugin.Annotations.Enums;

namespace StudioWhy.Terraform.Plugin.Schemas.Types;

public static class TerraformTypeOverrideExtensions
{
    public static TerraformType? ToTerraformType(this TerraformTypeOverride type)
    {
        return type switch
        {
            TerraformTypeOverride.String => new TerraformType.TfString(),
            TerraformTypeOverride.Number => new TerraformType.TfNumber(),
            TerraformTypeOverride.Bool => new TerraformType.TfBool(),
            _ => default,
        };
    }
}
