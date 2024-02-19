namespace StudioWhy.Terraform.Plugin.ProviderConfig;

public interface IProviderConfigurator<in T>
{
    Task ConfigureAsync(T config);
}
