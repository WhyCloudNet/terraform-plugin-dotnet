namespace StudioWhy.Terraform.Plugin.ResourceProvider;

public interface IDataSourceProvider<T>
{
    Task<T?> ReadAsync(T request);
}
