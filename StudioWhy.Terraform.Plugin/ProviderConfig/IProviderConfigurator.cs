namespace StudioWhy.Terraform.Plugin.ProviderConfig;

public interface IProviderConfigurator<T>
{
    Task ConfigureAsync(T config);
}
