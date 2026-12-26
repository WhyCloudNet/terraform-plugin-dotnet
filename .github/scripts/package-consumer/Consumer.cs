namespace PackageConsumer;

public static class Consumer
{
    public static System.Type HostOptions => typeof(StudioWhy.Terraform.Plugin.TerraformPluginHostOptions);

    public static System.Type TestHost => typeof(StudioWhy.Terraform.Plugin.Testing.TerraformTestHost);
}
