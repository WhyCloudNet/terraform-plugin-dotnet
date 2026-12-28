using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Testing;
using StudioWhy.Terraform.Plugin.Testing.Json;

namespace SampleProvider.Test;

[TestFixture(Category = TestCategory.Terraform)]
public class SampleProvider_Tests : TerraformProviderFixtureBase
{
    private const string SampleProviderName = "sampleprovider";

    public SampleProvider_Tests()
        : base(SampleProviderName)
    {
    }

    protected override void Configure(IServiceCollection services, IResourceRegistryContext registryContext)
    {
        services.AddSingleton<SampleConfigurator>();
        services.AddTerraformProviderConfigurator<Configuration, SampleConfigurator>();
        services.AddSingleton<IResourceProvider<SampleFileResource>, SampleFileResourceProvider>();
        registryContext.RegisterResource<SampleFileResource>($"{ProviderName}_file");
    }

    [Test]
    public async Task Apply_ForAFileResource_CreatesTheFileWithTheContent()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();

        string resourcePath = Path.Combine(terraform.WorkDir, "file.tf");
        string testFilePath = Path.Combine(terraform.WorkDir, "test.txt");
        string fileContent = "this is a test";

        await File.WriteAllTextAsync(resourcePath, $@"
resource ""{ProviderName}_file"" ""demo_file"" {{
path = ""{testFilePath.Replace("\\", "\\\\")}""
content = ""{fileContent}""
}}
");

        await terraform.PlanAsync();
        await terraform.ApplyAsync();

        Assert.That(File.Exists(testFilePath));
        Assert.That(await File.ReadAllTextAsync(testFilePath), Is.EqualTo(fileContent));
    }

    [Test]
    public async Task Apply_AfterChangingTheContent_UpdatesTheFile()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();

        string resourcePath = Path.Combine(terraform.WorkDir, "file.tf");
        string testFilePath = Path.Combine(terraform.WorkDir, "test.txt");

        await File.WriteAllTextAsync(resourcePath, $@"
resource ""{ProviderName}_file"" ""demo_file"" {{
path = ""{testFilePath.Replace("\\", "\\\\")}""
content = ""Content 1""
}}
");

        await terraform.PlanAsync();
        await terraform.ApplyAsync();

        string updatedContent = "Content 2";
        await File.WriteAllTextAsync(resourcePath, $@"
resource ""{ProviderName}_file"" ""demo_file"" {{
path = ""{testFilePath.Replace("\\", "\\\\")}""
content = ""{updatedContent}""
}}
");

        await terraform.PlanAsync();
        await terraform.ApplyAsync();

        Assert.That(File.Exists(testFilePath));
        Assert.That(await File.ReadAllTextAsync(testFilePath), Is.EqualTo(updatedContent));
    }

    [Test]
    public async Task Apply_AfterRemovingTheResource_DeletesTheFile()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();

        string resourcePath = Path.Combine(terraform.WorkDir, "file.tf");
        string testFilePath = Path.Combine(terraform.WorkDir, "test.txt");

        await File.WriteAllTextAsync(resourcePath, $@"
resource ""{ProviderName}_file"" ""demo_file"" {{
path = ""{testFilePath.Replace("\\", "\\\\")}""
content = ""Content""
}}
");

        await terraform.ApplyAsync();

        await File.WriteAllTextAsync(resourcePath, string.Empty);
        await terraform.PlanAsync();
        await terraform.ApplyAsync();

        Assert.That(File.Exists(testFilePath), Is.False);
    }

    [Test]
    public async Task Import_ForAnExistingFile_PlansNoChanges()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();

        string resourceAddress = $"{ProviderName}_file.imported";

        string resourcePath = Path.Combine(terraform.WorkDir, "imported.tf");
        string testFilePath = Path.Combine(terraform.WorkDir, "test.txt");
        await File.WriteAllTextAsync(testFilePath, "Something to import.");

        await File.WriteAllTextAsync(resourcePath, $@"
resource ""{ProviderName}_file"" ""imported"" {{
path = ""{testFilePath.Replace("\\", "\\\\")}""
content = ""Something to import.""
}}
");

        await terraform.ImportAsync(resourceAddress, testFilePath);

        TerraformJsonPlan changes = await terraform.PlanWithOutputAsync();
        Assert.That(changes.ResourceChanges.SelectMany(x => x.Change.Actions).All(x => x == "no-op"), Is.True);
    }

    [Test]
    public async Task Apply_WithAFileHeaderInTheProviderConfiguration_WritesTheHeaderBeforeTheContent()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync(configureProvider: false);

        await File.AppendAllTextAsync(terraform.WorkDir + "/conf.tf", $@"
provider ""{ProviderName}"" {{
  file_header = ""# File Header""
}}
");

        string resourcePath = Path.Combine(terraform.WorkDir, "file.tf");
        string testFilePath = Path.Combine(terraform.WorkDir, "test.txt");
        string fileContent = "this is a test";

        await File.WriteAllTextAsync(resourcePath, $@"
resource ""{ProviderName}_file"" ""demo_file"" {{
path = ""{testFilePath.Replace("\\", "\\\\")}""
content = ""{fileContent}""
}}
");

        await terraform.PlanAsync();
        await terraform.ApplyAsync();

        Assert.That(File.Exists(testFilePath));
        Assert.That(
            NormalizeLineEndings(await File.ReadAllTextAsync(testFilePath)),
            Is.EqualTo(NormalizeLineEndings($@"
# File Header
{fileContent}
".Trim())));
    }

    private static string NormalizeLineEndings(string input) => input.Replace("\r\n", "\n");
}
