using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

[TestFixture(TestOf = typeof(ProviderWarningScope), Category = TestCategory.Unit)]
public class ProviderWarningScope_Tests
{
    private const string FirstSummary = "first warning";
    private const string SecondSummary = "second warning";
    private const string ThirdSummary = "third warning";
    private const string Detail = "some detail";

    [Test]
    public void Add_InsideAScope_CollectsTheWarningInOrder()
    {
        using ProviderWarningScope scope = ProviderWarnings.BeginScope();

        ProviderWarnings.Add(FirstSummary, Detail);
        ProviderWarnings.Add(SecondSummary);

        Assert.That(scope.Warnings, Is.EqualTo(new[] { new ProviderWarning(FirstSummary, Detail), new ProviderWarning(SecondSummary) }));
    }

    [Test]
    public void Add_OutsideAScope_DropsTheWarningWithoutFailing()
    {
        Assert.That(() => ProviderWarnings.Add(FirstSummary, Detail), Throws.Nothing);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Add_WithoutASummary_Throws(string summary)
    {
        using ProviderWarningScope scope = ProviderWarnings.BeginScope();

        Assert.That(() => ProviderWarnings.Add(summary), Throws.InstanceOf<ArgumentException>());
        Assert.That(scope.Warnings, Is.Empty);
    }

    [Test]
    public async Task Add_AfterAnAwaitOnAnotherThread_IsStillCollected()
    {
        using ProviderWarningScope scope = ProviderWarnings.BeginScope();

        await Task.Delay(1);
        await Task.Run(() => ProviderWarnings.Add(FirstSummary));
        await Task.Yield();
        ProviderWarnings.Add(SecondSummary);

        Assert.That(scope.Warnings, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Add_FromSeveralTasksAtOnce_CollectsEveryWarning()
    {
        const int TaskCount = 50;
        using ProviderWarningScope scope = ProviderWarnings.BeginScope();

        Task[] tasks = new Task[TaskCount];
        for (int index = 0; index < TaskCount; index++)
        {
            tasks[index] = Task.Run(() => ProviderWarnings.Add(FirstSummary));
        }

        await Task.WhenAll(tasks);

        Assert.That(scope.Warnings, Has.Count.EqualTo(TaskCount));
    }

    [Test]
    public void Add_InANestedScope_GoesToTheInnerScopeOnlyAndTheOuterScopeResumesAfterIt()
    {
        using ProviderWarningScope outer = ProviderWarnings.BeginScope();
        ProviderWarnings.Add(FirstSummary);

        using (ProviderWarningScope inner = ProviderWarnings.BeginScope())
        {
            ProviderWarnings.Add(SecondSummary);
            Assert.That(inner.Warnings, Is.EqualTo(new[] { new ProviderWarning(SecondSummary) }));
        }

        ProviderWarnings.Add(ThirdSummary);

        Assert.That(outer.Warnings, Is.EqualTo(new[] { new ProviderWarning(FirstSummary), new ProviderWarning(ThirdSummary) }));
    }

    [Test]
    public void Add_AfterTheScopeIsDisposed_DoesNotChangeItsWarnings()
    {
        ProviderWarningScope scope = ProviderWarnings.BeginScope();
        ProviderWarnings.Add(FirstSummary);
        scope.Dispose();

        ProviderWarnings.Add(SecondSummary);

        Assert.That(scope.Warnings, Is.EqualTo(new[] { new ProviderWarning(FirstSummary) }));
    }

    [Test]
    public async Task Add_InTwoScopesRunningInParallel_KeepsEachScopesWarningsApart()
    {
        Task<string[]> first = CollectAsync(FirstSummary);
        Task<string[]> second = CollectAsync(SecondSummary);

        string[][] results = await Task.WhenAll(first, second);

        Assert.That(results[0], Is.EqualTo(new[] { FirstSummary, FirstSummary }));
        Assert.That(results[1], Is.EqualTo(new[] { SecondSummary, SecondSummary }));
    }

    private static async Task<string[]> CollectAsync(string summary)
    {
        using ProviderWarningScope scope = ProviderWarnings.BeginScope();
        ProviderWarnings.Add(summary);
        await Task.Delay(5);
        ProviderWarnings.Add(summary);
        return scope.Warnings.Select(warning => warning.Summary).ToArray();
    }
}
