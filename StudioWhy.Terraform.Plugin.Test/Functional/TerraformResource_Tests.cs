using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Testing;
using StudioWhy.Terraform.Plugin.Testing.Json;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

[TestFixture(Category = TestCategory.Terraform)]
public class TerraformResource_Tests : TerraformProviderFixtureBase
{
    private const string TestProviderName = "test";

    public TerraformResource_Tests()
        : base(TestProviderName)
    {
    }

    protected override void Configure(IServiceCollection services, IResourceRegistryContext registryContext)
    {
        services.AddSingleton<IResourceProvider<TestResource>, TestResourceProvider>();
        registryContext.RegisterResource<TestResource>($"{ProviderName}_resource");
    }

    [Test]
    public async Task Plan_ForAResourceWithEveryField_PlansACreateWithEveryValue()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();

        string resourcePath = Path.Combine(terraform.WorkDir, "file.tf");

        await File.WriteAllTextAsync(resourcePath, """
            resource "test_resource" "test" {
              required_string = "value"
              required_int = 1
              int_attribute = 1
              boolean_attribute = true
              float_attribute = 1.0
              double_attribute = 1.0
              string_set_attribute = ["one", "two"]
              string_list_attribute = ["one", "two", "three"]
              int_list_attribute = [1, 2, 3]
              string_map_attribute = {
                a = "one",
                b = "two",
                c = "three"
              }
              int_map_attribute = {
                a = 1,
                b = 2,
                c = 3
              }
              object_1 = {
                required_string = "value"
                nested_int = 1
              }
              object_2 = {
                required_string = "value"
              }
              tuple_attribute = [1, "value"]
            }
            """);

        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        Assert.That(plan.ResourceChanges, Has.Count.EqualTo(1));
        Assert.That(plan.ResourceChanges.Single().Change.Actions.Single(), Is.EqualTo("create"));
        Assert.That(plan.ResourceChanges.Single().Change.Before.ValueKind, Is.EqualTo(JsonValueKind.Null));

        string after = JsonSerializer.Serialize(plan.ResourceChanges.Single().Change.After, new JsonSerializerOptions() { WriteIndented = true });
        string expected = """
            {
              "boolean_attribute": true,
              "double_attribute": 1,
              "float_attribute": 1,
              "int_attribute": 1,
              "int_list_attribute": [
                1,
                2,
                3
              ],
              "int_map_attribute": {
                "a": 1,
                "b": 2,
                "c": 3
              },
              "object_1": {
                "nested_int": 1,
                "required_string": "value"
              },
              "object_2": {
                "required_string": "value"
              },
              "required_int": 1,
              "required_string": "value",
              "string_list_attribute": [
                "one",
                "two",
                "three"
              ],
              "string_map_attribute": {
                "a": "one",
                "b": "two",
                "c": "three"
              },
              "string_set_attribute": [
                "one",
                "two"
              ],
              "tuple_attribute": [
                1,
                "value"
              ]
            }
            """;

        Assert.That(after, Is.EqualTo(expected));
    }

    [Test]
    public async Task Plan_ForAResourceWithOnlyTheRequiredFields_PlansACreateWithNullOptionals()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();

        string resourcePath = Path.Combine(terraform.WorkDir, "file.tf");

        await File.WriteAllTextAsync(resourcePath, """
            resource "test_resource" "test" {
              required_string = "value"
              required_int = 1
              object_1 = {
                required_string = "test"
              }
              object_2 = {
                required_string = "test"
              }
            }
            """);

        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        Assert.That(plan.ResourceChanges, Has.Count.EqualTo(1));
        Assert.That(plan.ResourceChanges.Single().Change.Actions.Single(), Is.EqualTo("create"));
        Assert.That(plan.ResourceChanges.Single().Change.Before.ValueKind, Is.EqualTo(JsonValueKind.Null));

        string after = JsonSerializer.Serialize(plan.ResourceChanges.Single().Change.After, new JsonSerializerOptions() { WriteIndented = true });
        string expected = """
            {
              "boolean_attribute": null,
              "double_attribute": null,
              "float_attribute": null,
              "int_attribute": null,
              "int_list_attribute": null,
              "int_map_attribute": null,
              "object_1": {
                "nested_int": null,
                "required_string": "test"
              },
              "object_2": {
                "required_string": "test"
              },
              "required_int": 1,
              "required_string": "value",
              "string_list_attribute": null,
              "string_map_attribute": null,
              "string_set_attribute": null,
              "tuple_attribute": null
            }
            """;

        Assert.That(after, Is.EqualTo(expected));
    }
}
