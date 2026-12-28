using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Testing;
using StudioWhy.Terraform.Plugin.Testing.Json;

namespace DataSourceProvider.Test;

[TestFixture(Category = TestCategory.Terraform)]
public class SampleDataSourceProvider_Tests : TerraformProviderFixtureBase
{
    private const string DataSourceProviderName = "datasourceprovider";

    public SampleDataSourceProvider_Tests()
        : base(DataSourceProviderName)
    {
    }

    protected override void Configure(IServiceCollection services, IResourceRegistryContext registryContext)
    {
        services.AddSingleton<SampleConfigurator>();
        services.AddTerraformProviderConfigurator<Configuration, SampleConfigurator>();
        services.AddSingleton<IDataSourceProvider<SampleDataSource>, SampleDataSourceProvider>();
        registryContext.RegisterDataSource<SampleDataSource>($"{ProviderName}_data");
    }

    [Test]
    public async Task Plan_ForTheDataSourceWithoutProviderData_ReadsTheDefaultData()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();

        string resourcePath = Path.Combine(terraform.WorkDir, "file.tf");

        await File.WriteAllTextAsync(resourcePath, $@"
data ""{ProviderName}_data"" ""demo_data"" {{
id = ""test""
}}
");

        TerraformJsonPlan output = await terraform.PlanWithOutputAsync();

        Assert.That(output.PriorState.Values.RootModule.Resources[0].Values.GetProperty("data").GetString(), Is.EqualTo("No dummy data configured"));
    }

    [Test]
    public async Task Plan_ForTheDataSourceWithProviderData_ReadsTheConfiguredData()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync(configureProvider: false);

        string resourcePath = Path.Combine(terraform.WorkDir, "file.tf");

        await File.WriteAllTextAsync(resourcePath, $@"
provider ""{ProviderName}"" {{
    dummy_data = ""This is dummy data""
}}

data ""{ProviderName}_data"" ""demo_data"" {{
id = ""test""
}}

");

        TerraformJsonPlan output = await terraform.PlanWithOutputAsync();

        Assert.That(output.PriorState.Values.RootModule.Resources[0].Values.GetProperty("data").GetString(), Is.EqualTo("This is dummy data"));
    }
}
