using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

[TestFixture(TestOf = typeof(LifecycleConfigurator), Category = TestCategory.Terraform)]
public class LifecycleConfigurator_Tests : LifecycleFixtureBase
{
    private const string ValidEndpoint = "https://192.0.2.10";
    private const string InvalidEndpoint = "ftp://192.0.2.10";
    private const string ConfiguratorId = "configurator-id";

    private static string ProviderConfig(string endpoint)
    {
        return $$"""
            provider "{{LifecycleProviderName}}" {
              endpoint = "{{endpoint}}"
            }

            """;
    }

    private static string DataSourceConfig()
    {
        return $$"""
            data "{{DataSourceType}}" "found" {
              id = "{{ConfiguratorId}}"
            }

            """;
    }

    [Test]
    public async Task Plan_WithAnHttpsEndpoint_ConfiguresTheProvider()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync(configureProvider: false);
        Store.Save(new LifecycleResource { Id = ConfiguratorId, Name = "configured" });
        string config = ProviderConfig(ValidEndpoint) + DataSourceConfig();
        await File.WriteAllTextAsync(Path.Combine(terraform.WorkDir, "provider.tf"), config);

        await terraform.PlanAsync();

        Assert.That(Configurator.ConfiguredEndpoint, Is.EqualTo(ValidEndpoint));
    }

    [Test]
    public async Task Plan_WithAnEndpointThatIsNotHttps_FailsWithTheMessageOfTheProvider()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync(configureProvider: false);
        await File.WriteAllTextAsync(Path.Combine(terraform.WorkDir, "provider.tf"), ProviderConfig(InvalidEndpoint) + DataSourceConfig());

        await Assert.ThatAsync(
            async () => await terraform.PlanAsync(),
            Throws.TypeOf<TerraformCommandException>().With.Property(nameof(TerraformCommandException.Output)).Contains($"The endpoint {InvalidEndpoint} is not an https address."));
    }
}
