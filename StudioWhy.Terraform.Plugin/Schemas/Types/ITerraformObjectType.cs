namespace StudioWhy.Terraform.Plugin.Schemas.Types;

public interface ITerraformObjectType
{
    TerraformType ValueType { get; }
}
