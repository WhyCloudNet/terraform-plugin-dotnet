namespace StudioWhy.Terraform.Plugin.Schemas.Types;

public interface ITerraformTypeBuilder
{
    TerraformType GetTerraformType(Type t);
}
