using System.Threading.Tasks;
using StudioWhy.Terraform.Plugin.ResourceProvider;

namespace DataSourceProvider;

public class SampleDataSourceProvider : IDataSourceProvider<SampleDataSource>
{
    private readonly SampleConfigurator _configurator;

    public SampleDataSourceProvider(SampleConfigurator configurator)
    {
        _configurator = configurator;
    }

    public Task<SampleDataSource?> ReadAsync(SampleDataSource request)
    {
        return Task.FromResult<SampleDataSource?>(new SampleDataSource
        {
            Id = request.Id,
            Data = _configurator.Config?.Data ?? "No dummy data configured",
        });
    }
}
