using StudioWhy.Terraform.Plugin.Annotations.Enums;

namespace StudioWhy.Terraform.Plugin.Annotations.Interfaces;

public interface ITerraformTypeOverride
{
    public TerraformTypeOverride TerraformType { get; }
}
