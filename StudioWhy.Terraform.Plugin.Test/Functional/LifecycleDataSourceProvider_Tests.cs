using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Testing;
using StudioWhy.Terraform.Plugin.Testing.Json;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

[TestFixture(TestOf = typeof(LifecycleDataSourceProvider), Category = TestCategory.Terraform)]
public class LifecycleDataSourceProvider_Tests : LifecycleFixtureBase
{
    private const string LookedUpId = "lookup-id";
    private const string LookedUpName = "looked-up";
    private const string UnknownId = "lookup-missing";

    private static string DataSourceConfig(string id)
    {
        return $$"""
            data "{{DataSourceType}}" "found" {
              id = "{{id}}"
            }
            """;
    }

    [Test]
    public async Task Plan_ForAnExistingResource_ReadsItsNameIntoTheState()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        Store.Save(new LifecycleResource { Id = LookedUpId, Name = LookedUpName });
        await File.WriteAllTextAsync(Path.Combine(terraform.WorkDir, "data.tf"), DataSourceConfig(LookedUpId));

        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        Resource dataSource = plan.PriorState.Values.RootModule.Resources[0];
        Assert.That(dataSource.Mode, Is.EqualTo("data"));
        Assert.That(dataSource.Values.GetProperty("name").GetString(), Is.EqualTo(LookedUpName));
        Assert.That(dataSource.Values.GetProperty("id").GetString(), Is.EqualTo(LookedUpId));
    }

    [Test]
    public async Task Plan_ForAnUnknownId_FailsWithTheMessageOfTheProvider()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await File.WriteAllTextAsync(Path.Combine(terraform.WorkDir, "data.tf"), DataSourceConfig(UnknownId));

        await Assert.ThatAsync(
            async () => await terraform.PlanAsync(),
            Throws.TypeOf<TerraformCommandException>().With.Property(nameof(TerraformCommandException.Output)).Contains($"No resource with the id {UnknownId} exists."));
    }
}
