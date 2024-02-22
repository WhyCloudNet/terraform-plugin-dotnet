namespace StudioWhy.Terraform.Plugin.Annotations.Interfaces;

public interface IResourceRegistryContext
{
    void RegisterResource<T>(string resourceName);

    void RegisterDataSource<T>(string dataSourceName);
}
