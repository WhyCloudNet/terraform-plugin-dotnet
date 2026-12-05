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

namespace SchemaUpgrade.Test;

[TestFixture(Category = TestCategory.Terraform)]
public class UpgradableResourceProviderTest
{
    private const string ProviderName = "schemaupgrade";
    private const string StateFileName = "terraform.tfstate";
    private const string StoredValue = "some value";
    private const string StoredId = "3177850b-424f-462e-aaa2-6ce4d55fd186";
    private const int CurrentSchemaVersion = 2;
    private const int UnsupportedSchemaVersion = 0;

    private const string ResourceConfig = """
        resource "schemaupgrade_sampleresource" "item1" {
          data = "some value"
        }
        """;

    // State that an older release of the provider wrote: schema version 1 stores the text as "value", not "data".
    private const string VersionOneState = """
        {
          "version": 4,
          "terraform_version": "1.2.6",
          "serial": 1,
          "lineage": "7c851e05-d31f-41a1-a9d9-f5e49477864f",
          "outputs": {},
          "resources": [
            {
              "mode": "managed",
              "type": "schemaupgrade_sampleresource",
              "name": "item1",
              "provider": "provider[\"example.com/example/schemaupgrade\"]",
              "instances": [
                {
                  "schema_version": 1,
                  "attributes": {
                    "value": "some value",
                    "id": "3177850b-424f-462e-aaa2-6ce4d55fd186"
                  },
                  "sensitive_attributes": []
                }
              ]
            }
          ]
        }
        """;

    private TerraformTestHost _host;

    [OneTimeSetUp]
    public void Setup()
    {
        string terraformBin = Environment.GetEnvironmentVariable(TerraformTestEnvironment.BinaryVariable);
        if (string.IsNullOrEmpty(terraformBin))
        {
            Assert.Ignore(TerraformTestEnvironment.SkipMessage);
        }

        _host = new TerraformTestHost(terraformBin);
        _host.Start($"example.com/example/{ProviderName}", Configure);
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        if (_host != null)
        {
            await _host.DisposeAsync();
        }
    }

    private void Configure(IServiceCollection services, IResourceRegistryContext registryContext)
    {
        services.AddSingleton<IResourceProvider<UpgradableResourceV2>, UpgradableResourceProvider>();
        registryContext.RegisterResource<UpgradableResourceV2>($"{ProviderName}_sampleresource");
        services.AddTransient<IResourceUpgrader<UpgradableResourceV2>, UpgradableResourceUpgrader>();
    }

    private static async Task WriteResourceAndStateAsync(ITerraformTestInstance terraform, string state)
    {
        await File.WriteAllTextAsync(Path.Combine(terraform.WorkDir, "file.tf"), ResourceConfig);
        await File.WriteAllTextAsync(Path.Combine(terraform.WorkDir, StateFileName), state);
    }

    [Test]
    public async Task Plan_ForStateOfAnOlderSchemaVersion_UpgradesItAndPlansNoChanges()
    {
        using ITerraformTestInstance terraform = await _host.CreateTerraformTestInstanceAsync(ProviderName);
        await WriteResourceAndStateAsync(terraform, VersionOneState);

        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        // State should be upgraded, but there are no changes to apply.
        TerraformJsonChange resourceChange = plan.ResourceChanges.Single().Change;
        Assert.That(resourceChange.Actions.Single(), Is.EqualTo("no-op"));
        Assert.That(resourceChange.Before.GetProperty("data").GetString(), Is.EqualTo(StoredValue));
        Assert.That(resourceChange.After.GetProperty("data").GetString(), Is.EqualTo(resourceChange.Before.GetProperty("data").GetString()));
        Assert.That(resourceChange.Before.GetProperty("id").GetString(), Is.EqualTo(StoredId));
    }

    [Test]
    public async Task Apply_ForStateOfAnOlderSchemaVersion_WritesTheStateBackAtTheCurrentVersion()
    {
        using ITerraformTestInstance terraform = await _host.CreateTerraformTestInstanceAsync(ProviderName);
        await WriteResourceAndStateAsync(terraform, VersionOneState);

        await terraform.ApplyAsync();

        string state = await File.ReadAllTextAsync(Path.Combine(terraform.WorkDir, StateFileName));
        using JsonDocument document = JsonDocument.Parse(state);
        JsonElement instance = document.RootElement.GetProperty("resources")[0].GetProperty("instances")[0];
        Assert.That(instance.GetProperty("schema_version").GetInt32(), Is.EqualTo(CurrentSchemaVersion));
        JsonElement attributes = instance.GetProperty("attributes");
        Assert.That(attributes.GetProperty("data").GetString(), Is.EqualTo(StoredValue));
        Assert.That(attributes.GetProperty("id").GetString(), Is.EqualTo(StoredId));
        Assert.That(attributes.TryGetProperty("value", out JsonElement _), Is.False);
    }

    [Test]
    public async Task Plan_ForStateOfAnUnsupportedSchemaVersion_Fails()
    {
        using ITerraformTestInstance terraform = await _host.CreateTerraformTestInstanceAsync(ProviderName);
        string unsupportedVersionState = VersionOneState.Replace("\"schema_version\": 1", $"\"schema_version\": {UnsupportedSchemaVersion}");
        await WriteResourceAndStateAsync(terraform, unsupportedVersionState);

        TerraformCommandException exception = Assert.ThrowsAsync<TerraformCommandException>(async () => await terraform.PlanAsync());

        // The sample upgrader throws NotSupportedException, which is not a TerraformResourceProviderException, so Terraform
        // reports a plugin error and not a message of the provider.
        Assert.That(exception.Output, Does.Contain("UpgradeResourceState"));
    }
}
