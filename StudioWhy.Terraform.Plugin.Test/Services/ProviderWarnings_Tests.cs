using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// A provider reports warnings through <see cref="ProviderWarnings"/>, and the tfplugin5 and tfplugin6 services return them as
/// warning diagnostics next to a successful response. Every test runs once per protocol version.
/// </summary>
[TestFixture(ProtocolVersion.Tfplugin5, Category = TestCategory.Unit)]
[TestFixture(ProtocolVersion.Tfplugin6, Category = TestCategory.Unit)]
internal class ProviderWarnings_Tests
{
    private const string FirstSummary = "The uninstall reported a failure.";
    private const string FirstDetail = "The command exited with code 1, but the program is gone.";
    private const string SecondSummary = "The cache could not be cleared.";
    private const string SecondDetail = "The cache directory is read-only.";

    private readonly ProtocolVersion _version;
    private FakeProviderBackend _backend;
    private IProviderProtocol _protocol;

    public ProviderWarnings_Tests(ProtocolVersion version)
    {
        _version = version;
    }

    private static ProtocolTestObject Prior()
    {
        return new ProtocolTestObject { Id = ProtocolTestData.GeneratedId, Name = ProtocolTestData.PriorName };
    }

    private static ProtocolTestObject Planned()
    {
        return new ProtocolTestObject { Name = ProtocolTestData.PlannedName };
    }

    [SetUp]
    public void SetUp()
    {
        _backend = new FakeProviderBackend();
        FakeHostApplicationLifetime lifetime = new FakeHostApplicationLifetime();
        _protocol = _version == ProtocolVersion.Tfplugin5
            ? new Tfplugin5Protocol(_backend, lifetime, hasConfigurator: true)
            : new Tfplugin6Protocol(_backend, lifetime, hasConfigurator: true);
    }

    [Test]
    public async Task ApplyResourceChange_WhenDeleteReportsAWarning_ReturnsItAsAWarningAndSucceeds()
    {
        _backend.WarningsToReport.Add(new ProviderWarning(FirstSummary, FirstDetail));

        ProtocolResponse response = await _protocol.ApplyResourceChangeAsync(ProtocolTestData.ResourceTypeName, Prior(), null);

        Assert.That(response.Warnings, Is.EqualTo(new[] { new ProtocolWarning(FirstSummary, FirstDetail) }));
        Assert.That(response.ErrorDiagnostics, Is.Empty);
        Assert.That(response.Diagnostics, Has.Count.EqualTo(1));
        Assert.That(response.States, Is.Empty);
        Assert.That(_backend.Deleted, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task ApplyResourceChange_WhenDeleteReportsSeveralWarnings_ReturnsAllOfThemInOrder()
    {
        _backend.WarningsToReport.Add(new ProviderWarning(FirstSummary, FirstDetail));
        _backend.WarningsToReport.Add(new ProviderWarning(SecondSummary, SecondDetail));

        ProtocolResponse response = await _protocol.ApplyResourceChangeAsync(ProtocolTestData.ResourceTypeName, Prior(), null);

        Assert.That(
            response.Warnings,
            Is.EqualTo(new[] { new ProtocolWarning(FirstSummary, FirstDetail), new ProtocolWarning(SecondSummary, SecondDetail) }));
        Assert.That(response.ErrorDiagnostics, Is.Empty);
    }

    [Test]
    public async Task ApplyResourceChange_WhenAWarningHasNoDetail_ReturnsItWithAnEmptyDetail()
    {
        _backend.WarningsToReport.Add(new ProviderWarning(FirstSummary));

        ProtocolResponse response = await _protocol.ApplyResourceChangeAsync(ProtocolTestData.ResourceTypeName, Prior(), null);

        Assert.That(response.Warnings, Is.EqualTo(new[] { new ProtocolWarning(FirstSummary, string.Empty) }));
    }

    [Test]
    public async Task ApplyResourceChange_WhenCreateReportsAWarning_ReturnsTheNewStateAndTheWarning()
    {
        _backend.WarningsToReport.Add(new ProviderWarning(FirstSummary, FirstDetail));

        ProtocolResponse response = await _protocol.ApplyResourceChangeAsync(ProtocolTestData.ResourceTypeName, null, Planned());

        Assert.That(response.Warnings, Is.EqualTo(new[] { new ProtocolWarning(FirstSummary, FirstDetail) }));
        Assert.That(response.ErrorDiagnostics, Is.Empty);
        Assert.That(response.States, Has.Count.EqualTo(1));
        Assert.That(response.States[0].Id, Is.EqualTo(ProtocolTestData.GeneratedId));
    }

    [Test]
    public async Task ApplyResourceChange_WhenUpdateReportsAWarning_ReturnsTheNewStateAndTheWarning()
    {
        _backend.WarningsToReport.Add(new ProviderWarning(FirstSummary, FirstDetail));

        ProtocolResponse response = await _protocol.ApplyResourceChangeAsync(ProtocolTestData.ResourceTypeName, Prior(), Planned());

        Assert.That(response.Warnings, Is.EqualTo(new[] { new ProtocolWarning(FirstSummary, FirstDetail) }));
        Assert.That(response.ErrorDiagnostics, Is.Empty);
        Assert.That(response.States, Has.Count.EqualTo(1));
        Assert.That(response.States[0].Name, Is.EqualTo(ProtocolTestData.PlannedName));
    }

    [Test]
    public async Task ReadResource_WhenTheProviderReportsAWarning_ReturnsTheStateAndTheWarning()
    {
        _backend.WarningsToReport.Add(new ProviderWarning(FirstSummary, FirstDetail));

        ProtocolResponse response = await _protocol.ReadResourceAsync(ProtocolTestData.ResourceTypeName, Prior());

        Assert.That(response.Warnings, Is.EqualTo(new[] { new ProtocolWarning(FirstSummary, FirstDetail) }));
        Assert.That(response.ErrorDiagnostics, Is.Empty);
        Assert.That(response.States, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task ApplyResourceChange_WhenTheProviderReportsNoWarning_ReturnsNoDiagnostics()
    {
        ProtocolResponse response = await _protocol.ApplyResourceChangeAsync(ProtocolTestData.ResourceTypeName, Prior(), null);

        Assert.That(response.Diagnostics, Is.Empty);
        Assert.That(response.Warnings, Is.Empty);
    }

    [Test]
    public async Task ApplyResourceChange_AfterACallThatWarned_DoesNotRepeatTheWarningInTheNextCall()
    {
        _backend.WarningsToReport.Add(new ProviderWarning(FirstSummary, FirstDetail));
        await _protocol.ApplyResourceChangeAsync(ProtocolTestData.ResourceTypeName, Prior(), null);
        _backend.WarningsToReport.Clear();

        ProtocolResponse response = await _protocol.ApplyResourceChangeAsync(ProtocolTestData.ResourceTypeName, Prior(), null);

        Assert.That(response.Warnings, Is.Empty);
    }

    [Test]
    public async Task ApplyResourceChange_WhenTheProviderWarnsAndThenFails_ReturnsOnlyTheErrorAsBefore()
    {
        _backend.WarningsToReport.Add(new ProviderWarning(FirstSummary, FirstDetail));
        _backend.Failure = new TerraformResourceProviderException(ProtocolTestData.ProviderFailureMessage);

        ProtocolResponse response = await _protocol.ApplyResourceChangeAsync(ProtocolTestData.ResourceTypeName, Prior(), null);

        Assert.That(response.ErrorDiagnostics, Is.EqualTo(new[] { ProtocolTestData.ProviderFailureMessage }));
        Assert.That(response.Diagnostics, Is.EqualTo(new[] { ProtocolTestData.ProviderFailureMessage }));
        Assert.That(response.Warnings, Is.Empty);
    }

    [Test]
    public void ApplyResourceChange_WhenTheProviderWarnsAndThenFailsUnexpectedly_StillThrowsTheSameException()
    {
        _backend.WarningsToReport.Add(new ProviderWarning(FirstSummary, FirstDetail));
        _backend.Failure = new InvalidOperationException(ProtocolTestData.UnexpectedFailureMessage);

        Assert.That(
            () => _protocol.ApplyResourceChangeAsync(ProtocolTestData.ResourceTypeName, Prior(), null),
            Throws.TypeOf<InvalidOperationException>().With.Message.EqualTo(ProtocolTestData.UnexpectedFailureMessage));
    }
}
