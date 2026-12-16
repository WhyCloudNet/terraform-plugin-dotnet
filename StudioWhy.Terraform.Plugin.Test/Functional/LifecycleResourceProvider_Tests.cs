using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Testing;
using StudioWhy.Terraform.Plugin.Testing.Json;

namespace StudioWhy.Terraform.Plugin.Test.Functional;

[TestFixture(TestOf = typeof(LifecycleResourceProvider), Category = TestCategory.Terraform)]
public class LifecycleResourceProvider_Tests : LifecycleFixtureBase
{
    private const string ResourceAddress = ResourceType + ".test";
    private const string ImportedAddress = ResourceType + ".imported";
    private const string ConfigFileName = "resource.tf";
    private const string Create = "create";
    private const string Update = "update";
    private const string Delete = "delete";
    private const string NoOp = "no-op";
    private const string InitialName = "first";
    private const string ChangedName = "second";
    private const int InitialSize = 1;
    private const int ChangedSize = 2;
    private const int ExternalSize = 50;
    private const string ExamplePassword = "example-password";
    private const string SensitiveMask = "(sensitive value)";
    private const string KnownAfterApply = "(known after apply)";
    private const string ImportedId = "imported-id";
    private const string UnknownId = "does-not-exist";
    private const string FirstRegion = "eu-west";
    private const string SecondRegion = "us-east";
    private const string TriggerKey = "env";
    private const string SecondTriggerKey = "tier";
    private const string FirstTriggerValue = "prod";
    private const string SecondTriggerValue = "dev";
    private const string NoChanges = "No changes.";
    private const string StateFileName = "terraform.tfstate";
    private const string StoredResourceId = "stored-id";
    private const int OlderSchemaVersion = 0;
    private const string MustBeReplaced = "must be replaced";
    private const string ForcesReplacement = "forces replacement";
    private const string DeleteWarningSummary = "The uninstall reported a failure";
    private const string DeleteWarningDetail = "The uninstall command failed, but the resource is gone.";
    private const string WarningPrefix = "Warning:";
    private const string ErrorPrefix = "Error:";
    private const string CustomLabel = "custom-label";
    private const string PlainName = "plain";
    private const string DependentName = "dependent";

    private static string ResourceConfig(string name, int? size = null, string secret = null, string region = null, IReadOnlyDictionary<string, string> triggers = null)
    {
        string sizeLine = size is null ? string.Empty : $"  size = {size}\n";
        string secretLine = secret is null ? string.Empty : $"  secret = \"{secret}\"\n";
        string regionLine = region is null ? string.Empty : $"  region = \"{region}\"\n";
        string triggersLine = triggers is null
            ? string.Empty
            : "  triggers = {\n" + string.Concat(triggers.Select(trigger => $"    {trigger.Key} = \"{trigger.Value}\"\n")) + "  }\n";
        return $$"""
            resource "{{ResourceType}}" "test" {
              name = "{{name}}"
            {{sizeLine}}{{secretLine}}{{regionLine}}{{triggersLine}}}
            """;
    }

    private static Dictionary<string, string> Triggers(string firstValue, string secondValue)
    {
        return new Dictionary<string, string> { { TriggerKey, firstValue }, { SecondTriggerKey, secondValue } };
    }

    // State of an older schema version in which the computed label was never stored, so it is null.
    private static string OlderStateWithANullComputedLabel()
    {
        return $$"""
            {
              "version": 4,
              "terraform_version": "1.2.6",
              "serial": 1,
              "lineage": "7c851e05-d31f-41a1-a9d9-f5e49477864f",
              "outputs": {},
              "resources": [
                {
                  "mode": "managed",
                  "type": "{{ResourceType}}",
                  "name": "test",
                  "provider": "provider[\"example.com/example/{{LifecycleProviderName}}\"]",
                  "instances": [
                    {
                      "schema_version": {{OlderSchemaVersion}},
                      "attributes": {
                        "id": "{{StoredResourceId}}",
                        "name": "{{InitialName}}",
                        "label": null
                      },
                      "sensitive_attributes": []
                    }
                  ]
                }
              ]
            }
            """;
    }

    private static string ImportedConfig(string name, int? size)
    {
        string sizeLine = size is null ? string.Empty : $"  size = {size}\n";
        return $$"""
            resource "{{ResourceType}}" "imported" {
              name = "{{name}}"
            {{sizeLine}}}
            """;
    }

    private static string LabelledResourceConfig(string name, string labelExpression, string resourceName = "test")
    {
        return $$"""
            resource "{{ResourceType}}" "{{resourceName}}" {
              name = "{{name}}"
              label = {{labelExpression}}
            }
            """;
    }

    private LifecyclePlanRecord LastPlanOf(string name)
    {
        return Store.PlanRecords.Last(record => record.Name == name);
    }

    private static Task WriteConfigAsync(ITerraformTestInstance terraform, string content)
    {
        return File.WriteAllTextAsync(Path.Combine(terraform.WorkDir, ConfigFileName), content);
    }

    private static async Task<JsonElement> ReadStateValuesAsync(ITerraformTestInstance terraform, string address)
    {
        string stateJson = await terraform.RunCommandAsync("show -json");
        using JsonDocument document = JsonDocument.Parse(stateJson);
        JsonElement resources = document.RootElement.GetProperty("values").GetProperty("root_module").GetProperty("resources");
        foreach (JsonElement resource in resources.EnumerateArray())
        {
            if (resource.GetProperty("address").GetString() == address)
            {
                return resource.GetProperty("values").Clone();
            }
        }

        Assert.Fail($"The state has no resource {address}.");
        return default;
    }

    private static async Task<string> ApplyAndReadIdAsync(ITerraformTestInstance terraform)
    {
        await terraform.ApplyAsync();
        JsonElement values = await ReadStateValuesAsync(terraform, ResourceAddress);
        return values.GetProperty("id").GetString();
    }

    [TearDown]
    public void TearDown()
    {
        // The store is shared by every test of the fixture, so a warning must not carry over to the next test.
        if (Store is not null)
        {
            Store.DeleteWarning = null;
        }
    }

    [Test]
    public async Task Plan_ForANewResource_CreatesItAndLeavesTheComputedValuesUnknown()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, InitialSize));

        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        TerraformJsonResourceChange change = plan.ResourceChanges.Single();
        Assert.That(change.Change.Actions.Single(), Is.EqualTo(Create));
        Assert.That(change.Change.After.GetProperty("name").GetString(), Is.EqualTo(InitialName));
        Assert.That(change.Change.After.GetProperty("size").GetInt32(), Is.EqualTo(InitialSize));
        Assert.That(change.Change.After.TryGetProperty("id", out JsonElement _), Is.False);
        Assert.That(change.Change.After.TryGetProperty("label", out JsonElement _), Is.False);
    }

    [Test]
    public async Task Apply_ForANewResource_StoresItAndFillsTheComputedId()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, InitialSize));

        string id = await ApplyAndReadIdAsync(terraform);

        Assert.That(id, Is.Not.Empty);
        LifecycleResource stored = Store.Find(id);
        Assert.That(stored, Is.Not.Null);
        Assert.That(stored.Name, Is.EqualTo(InitialName));
        Assert.That(stored.Size, Is.EqualTo(InitialSize));
    }

    [Test]
    public async Task Apply_ForANewResource_ComputesTheLabelFromTheName()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName));
        await terraform.ApplyAsync();

        JsonElement values = await ReadStateValuesAsync(terraform, ResourceAddress);

        Assert.That(values.GetProperty("label").GetString(), Is.EqualTo(LifecycleResourceProvider.LabelFor(InitialName)));
    }

    [Test]
    public async Task Plan_ForALabelLeftUnsetWhoseStateHasAValue_GivesTheProviderANullLabelInTheConfig()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(PlainName));
        await terraform.ApplyAsync();

        await terraform.PlanWithOutputAsync();

        LifecyclePlanRecord plan = LastPlanOf(PlainName);
        Assert.That(plan.PriorLabel, Is.EqualTo(LifecycleResourceProvider.LabelFor(PlainName)));
        Assert.That(plan.ProposedLabel, Is.EqualTo(LifecycleResourceProvider.LabelFor(PlainName)));
        Assert.That(plan.ConfigLabel, Is.Null);
        Assert.That(plan.ConfigLabelState, Is.EqualTo(ConfigValueState.Null));
    }

    [Test]
    public async Task Plan_ForALabelSetInTheConfig_GivesTheProviderAKnownLabelInTheConfig()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, LabelledResourceConfig(PlainName, $"\"{CustomLabel}\""));

        await terraform.PlanWithOutputAsync();

        LifecyclePlanRecord plan = LastPlanOf(PlainName);
        Assert.That(plan.ConfigLabel, Is.EqualTo(CustomLabel));
        Assert.That(plan.ConfigLabelState, Is.EqualTo(ConfigValueState.Known));
    }

    [Test]
    public async Task Plan_ForALabelSetToAValueThatIsKnownAfterApply_GivesTheProviderAnUnknownLabelInTheConfig()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(PlainName) + "\n" + LabelledResourceConfig(DependentName, $"{ResourceAddress}.label", "dependent"));

        await terraform.PlanWithOutputAsync();

        LifecyclePlanRecord plan = LastPlanOf(DependentName);
        Assert.That(plan.ConfigLabel, Is.Null);
        Assert.That(plan.ConfigLabelState, Is.EqualTo(ConfigValueState.Unknown));
        Assert.That(LastPlanOf(PlainName).ConfigLabelState, Is.EqualTo(ConfigValueState.Null));
    }

    [Test]
    public async Task Plan_AfterApply_HasNoChanges()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, InitialSize));
        await terraform.ApplyAsync();

        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        Assert.That(plan.ResourceChanges.Single().Change.Actions.Single(), Is.EqualTo(NoOp));
    }

    [Test]
    public async Task Apply_AfterChangingAnOptionalValue_UpdatesTheResourceInPlace()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, InitialSize));
        string id = await ApplyAndReadIdAsync(terraform);

        await WriteConfigAsync(terraform, ResourceConfig(InitialName, ChangedSize));
        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();
        await terraform.ApplyAsync();

        Assert.That(plan.ResourceChanges.Single().Change.Actions.Single(), Is.EqualTo(Update));
        Assert.That(plan.ResourceChanges.Single().Change.Before.GetProperty("size").GetInt32(), Is.EqualTo(InitialSize));
        Assert.That(plan.ResourceChanges.Single().Change.After.GetProperty("size").GetInt32(), Is.EqualTo(ChangedSize));
        Assert.That(Store.Find(id).Size, Is.EqualTo(ChangedSize));
        JsonElement values = await ReadStateValuesAsync(terraform, ResourceAddress);
        Assert.That(values.GetProperty("id").GetString(), Is.EqualTo(id));
    }

    [Test]
    public async Task Apply_AfterChangingTheName_UpdatesInPlaceAndRecomputesTheLabel()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName));
        string id = await ApplyAndReadIdAsync(terraform);

        await WriteConfigAsync(terraform, ResourceConfig(ChangedName));
        string planText = await terraform.PlanAsync();
        await terraform.ApplyAsync();

        Assert.That(planText, Does.Contain("update in-place"));
        Assert.That(planText, Does.Contain(KnownAfterApply));
        JsonElement values = await ReadStateValuesAsync(terraform, ResourceAddress);
        Assert.That(values.GetProperty("id").GetString(), Is.EqualTo(id));
        Assert.That(values.GetProperty("label").GetString(), Is.EqualTo(LifecycleResourceProvider.LabelFor(ChangedName)));
        Assert.That(Store.Find(id).Label, Is.EqualTo(LifecycleResourceProvider.LabelFor(ChangedName)));
    }

    [Test]
    public async Task Apply_WithTheReplaceOption_DestroysTheOldResourceAndCreatesANewOne()
    {
        // The host cannot ask Terraform for a forced replacement on its own: the plan response has no
        // requires-replace paths. The replace option of the Terraform command is what exercises replacement here.
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName));
        string oldId = await ApplyAndReadIdAsync(terraform);

        string planText = await terraform.RunCommandAsync($"plan -no-color -replace={ResourceAddress}");
        await terraform.RunCommandAsync($"apply -no-color -input=false -auto-approve=true -replace={ResourceAddress}");

        Assert.That(planText, Does.Contain("will be replaced, as requested"));
        JsonElement values = await ReadStateValuesAsync(terraform, ResourceAddress);
        string newId = values.GetProperty("id").GetString();
        Assert.That(newId, Is.Not.EqualTo(oldId));
        Assert.That(Store.Find(oldId), Is.Null);
        Assert.That(Store.Find(newId), Is.Not.Null);
    }

    [Test]
    public async Task Destroy_AfterApply_RemovesTheResourceFromTheStoreAndTheState()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName));
        string id = await ApplyAndReadIdAsync(terraform);

        await terraform.RunCommandAsync("destroy -no-color -input=false -auto-approve=true");

        Assert.That(Store.Find(id), Is.Null);
        string stateList = await terraform.RunCommandAsync("state list");
        Assert.That(stateList.Trim(), Is.Empty);
    }

    [Test]
    public async Task Destroy_WhenTheProviderReportsAWarning_ShowsItAndStillRemovesTheResource()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName));
        string id = await ApplyAndReadIdAsync(terraform);
        Store.DeleteWarning = new ProviderWarning(DeleteWarningSummary, DeleteWarningDetail);

        string output = await terraform.RunCommandAsync("destroy -no-color -input=false -auto-approve=true");

        Assert.That(output, Does.Contain(WarningPrefix + " " + DeleteWarningSummary));
        Assert.That(output, Does.Contain(DeleteWarningDetail));
        Assert.That(output, Does.Not.Contain(ErrorPrefix));
        Assert.That(Store.Find(id), Is.Null);
        string stateList = await terraform.RunCommandAsync("state list");
        Assert.That(stateList.Trim(), Is.Empty);
    }

    [Test]
    public async Task Destroy_WhenTheProviderReportsNoWarning_ShowsNoWarning()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName));
        await ApplyAndReadIdAsync(terraform);

        string output = await terraform.RunCommandAsync("destroy -no-color -input=false -auto-approve=true");

        Assert.That(output, Does.Not.Contain(WarningPrefix));
    }

    [Test]
    public async Task Plan_AfterChangingARequiresReplaceAttribute_ShowsThatTheResourceMustBeReplaced()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, region: FirstRegion));
        await terraform.ApplyAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, region: SecondRegion));

        string output = await terraform.RunCommandAsync("plan -no-color -input=false");
        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        Assert.That(output, Does.Contain(MustBeReplaced));
        Assert.That(output, Does.Contain(ForcesReplacement));
        Assert.That(plan.ResourceChanges.Single().Change.Actions, Is.EqualTo(new[] { Delete, Create }));
    }

    [Test]
    public async Task Plan_ForAnUnchangedRequiresReplaceMapInsideAWrapper_ShowsNoChanges()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, triggers: Triggers(FirstTriggerValue, FirstTriggerValue)));
        await terraform.ApplyAsync();

        string output = await terraform.RunCommandAsync("plan -no-color -input=false");
        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        Assert.That(output, Does.Contain(NoChanges));
        Assert.That(output, Does.Not.Contain(MustBeReplaced));
        Assert.That(plan.ResourceChanges.Single().Change.Actions.Single(), Is.EqualTo(NoOp));
    }

    [Test]
    public async Task Plan_AfterChangingAValueOfARequiresReplaceMapInsideAWrapper_ShowsThatTheResourceMustBeReplaced()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, triggers: Triggers(FirstTriggerValue, FirstTriggerValue)));
        await terraform.ApplyAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, triggers: Triggers(FirstTriggerValue, SecondTriggerValue)));

        string output = await terraform.RunCommandAsync("plan -no-color -input=false");
        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        Assert.That(output, Does.Contain(MustBeReplaced));
        Assert.That(plan.ResourceChanges.Single().Change.Actions, Is.EqualTo(new[] { Delete, Create }));
    }

    [Test]
    public async Task Plan_AfterAddingAKeyToARequiresReplaceMapInsideAWrapper_ShowsThatTheResourceMustBeReplaced()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, triggers: new Dictionary<string, string> { { TriggerKey, FirstTriggerValue } }));
        await terraform.ApplyAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, triggers: Triggers(FirstTriggerValue, FirstTriggerValue)));

        string output = await terraform.RunCommandAsync("plan -no-color -input=false");

        Assert.That(output, Does.Contain(MustBeReplaced));
    }

    [Test]
    public async Task Apply_AfterChangingAValueOfARequiresReplaceMapInsideAWrapper_ReplacesTheResource()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, triggers: Triggers(FirstTriggerValue, FirstTriggerValue)));
        string firstId = await ApplyAndReadIdAsync(terraform);
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, triggers: Triggers(FirstTriggerValue, SecondTriggerValue)));

        string secondId = await ApplyAndReadIdAsync(terraform);

        Assert.That(secondId, Is.Not.EqualTo(firstId));
        Assert.That(Store.Find(firstId), Is.Null);
        Assert.That(Store.Find(secondId).Triggers.Value.Value[SecondTriggerKey], Is.EqualTo(SecondTriggerValue));
    }

    [Test]
    public async Task Apply_AfterChangingARequiresReplaceAttribute_ReplacesTheResource()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, region: FirstRegion));
        string firstId = await ApplyAndReadIdAsync(terraform);
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, region: SecondRegion));

        string secondId = await ApplyAndReadIdAsync(terraform);

        Assert.That(secondId, Is.Not.EqualTo(firstId));
        Assert.That(Store.Find(firstId), Is.Null);
        Assert.That(Store.Find(secondId).Region, Is.EqualTo(SecondRegion));
    }

    [Test]
    public async Task Plan_AfterChangingOnlyAnAttributeThatDoesNotRequireAReplace_PlansAnUpdateInPlace()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, InitialSize, region: FirstRegion));
        await terraform.ApplyAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, ChangedSize, region: FirstRegion));

        string output = await terraform.RunCommandAsync("plan -no-color -input=false");
        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        Assert.That(output, Does.Not.Contain(MustBeReplaced));
        Assert.That(plan.ResourceChanges.Single().Change.Actions.Single(), Is.EqualTo(Update));
    }

    [Test]
    public async Task Apply_AfterRemovingTheResourceFromTheConfig_DeletesIt()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName));
        string id = await ApplyAndReadIdAsync(terraform);

        await WriteConfigAsync(terraform, string.Empty);
        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();
        await terraform.ApplyAsync();

        Assert.That(plan.ResourceChanges.Single().Change.Actions.Single(), Is.EqualTo(Delete));
        Assert.That(Store.Find(id), Is.Null);
    }

    [Test]
    public async Task Plan_AfterAnExternalChange_RefreshesTheStateAndPlansToRestoreTheConfiguredValue()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, InitialSize));
        string id = await ApplyAndReadIdAsync(terraform);
        LifecycleResource changed = Store.Find(id);
        changed.Size = ExternalSize;
        Store.Save(changed);

        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        TerraformJsonChange change = plan.ResourceChanges.Single().Change;
        Assert.That(change.Actions.Single(), Is.EqualTo(Update));
        Assert.That(change.Before.GetProperty("size").GetInt32(), Is.EqualTo(ExternalSize));
        Assert.That(change.After.GetProperty("size").GetInt32(), Is.EqualTo(InitialSize));
    }

    [Test]
    public async Task Plan_AfterTheResourceWasDeletedExternally_PlansToCreateItAgain()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName));
        string id = await ApplyAndReadIdAsync(terraform);
        Store.Remove(id);

        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        Assert.That(plan.ResourceChanges.Single().Change.Actions.Single(), Is.EqualTo(Create));
    }

    [Test]
    public async Task Plan_ForStateOfAnOlderSchemaVersionWithANullComputedValue_UpgradesItAndPlansNoChanges()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        Store.Save(new LifecycleResource { Id = StoredResourceId, Name = InitialName, Label = LifecycleResourceProvider.LabelFor(InitialName) });
        await WriteConfigAsync(terraform, ResourceConfig(InitialName));
        await File.WriteAllTextAsync(Path.Combine(terraform.WorkDir, StateFileName), OlderStateWithANullComputedLabel());

        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();

        Assert.That(plan.ResourceChanges.Single().Change.Actions.Single(), Is.EqualTo(NoOp));
    }

    [Test]
    public async Task Apply_ForStateOfAnOlderSchemaVersionWithANullComputedValue_KeepsTheResourceAndTheValueTheProviderReads()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        Store.Save(new LifecycleResource { Id = StoredResourceId, Name = InitialName, Label = LifecycleResourceProvider.LabelFor(InitialName) });
        await WriteConfigAsync(terraform, ResourceConfig(InitialName));
        await File.WriteAllTextAsync(Path.Combine(terraform.WorkDir, StateFileName), OlderStateWithANullComputedLabel());

        await terraform.ApplyAsync();

        JsonElement values = await ReadStateValuesAsync(terraform, ResourceAddress);
        Assert.That(values.GetProperty("id").GetString(), Is.EqualTo(StoredResourceId));
        Assert.That(values.GetProperty("label").GetString(), Is.EqualTo(LifecycleResourceProvider.LabelFor(InitialName)));
        Assert.That(Store.Find(StoredResourceId), Is.Not.Null);
    }

    [Test]
    public async Task RefreshOnlyApply_WhenTheProviderReadsANullComputedValue_StoresItAsNull()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName));
        string id = await ApplyAndReadIdAsync(terraform);
        LifecycleResource stored = Store.Find(id);
        stored.Label = null;
        Store.Save(stored);

        await terraform.RunCommandAsync("apply -refresh-only -auto-approve -no-color -input=false");

        JsonElement values = await ReadStateValuesAsync(terraform, ResourceAddress);
        Assert.That(values.GetProperty("id").GetString(), Is.EqualTo(id));
        Assert.That(values.GetProperty("label").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public async Task Import_ForAnExistingResource_FillsTheStateSoThatThePlanHasNoChanges()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        Store.Save(new LifecycleResource
        {
            Id = ImportedId,
            Name = InitialName,
            Size = InitialSize,
            Label = LifecycleResourceProvider.LabelFor(InitialName),
        });
        string config = ImportedConfig(InitialName, InitialSize);
        await WriteConfigAsync(terraform, config);

        await terraform.ImportAsync(ImportedAddress, ImportedId);

        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();
        Assert.That(plan.ResourceChanges.Single().Change.Actions.Single(), Is.EqualTo(NoOp));
        JsonElement values = await ReadStateValuesAsync(terraform, ImportedAddress);
        Assert.That(values.GetProperty("id").GetString(), Is.EqualTo(ImportedId));
        Assert.That(values.GetProperty("label").GetString(), Is.EqualTo(LifecycleResourceProvider.LabelFor(InitialName)));
    }

    [Test]
    public async Task Import_ForAnUnknownId_FailsWithTheMessageOfTheProvider()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        string config = ImportedConfig(InitialName, null);
        await WriteConfigAsync(terraform, config);

        await Assert.ThatAsync(
            async () => await terraform.ImportAsync(ImportedAddress, UnknownId),
            Throws.TypeOf<TerraformCommandException>().With.Property(nameof(TerraformCommandException.Output)).Contains($"No resource with the id {UnknownId} exists."));
    }

    [Test]
    public async Task Plan_ForASensitiveAttribute_MasksTheValueInTheOutput()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, secret: ExamplePassword));

        string planText = await terraform.PlanAsync();

        Assert.That(planText, Does.Contain(SensitiveMask));
        Assert.That(planText, Does.Not.Contain(ExamplePassword));
    }

    [Test]
    public async Task Apply_ForASensitiveAttribute_MarksItSensitiveInTheStateButStoresTheValue()
    {
        using ITerraformTestInstance terraform = await CreateTerraformAsync();
        await WriteConfigAsync(terraform, ResourceConfig(InitialName, secret: ExamplePassword));

        string id = await ApplyAndReadIdAsync(terraform);

        Assert.That(Store.Find(id).Secret, Is.EqualTo(ExamplePassword));
        TerraformJsonPlan plan = await terraform.PlanWithOutputAsync();
        Resource resource = plan.PriorState.Values.RootModule.Resources.Single();
        Assert.That(resource.SensitiveValues.GetProperty("secret").GetBoolean(), Is.True);
    }
}
