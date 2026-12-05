using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Test.Services;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

[TestFixture(Category = TestCategory.Unit)]
internal class DefaultResourceUpgrader_Tests
{
    private const long CurrentSchemaVersion = 1;
    private const long OlderSchemaVersion = 0;
    private const long NewerSchemaVersion = 2;
    private const long UnknownSchemaVersion = 99;
    private const long NegativeSchemaVersion = -1;
    private const long UnversionedCurrentSchemaVersion = 0;
    private const long UnversionedNewerSchemaVersion = 1;
    private const string CurrentJson = """
        {
          "id": "abc",
          "name": "current"
        }
        """;

    private const string OlderJson = """
        {
          "name": "older"
        }
        """;

    private const string OlderJsonWithARemovedField = """
        {
          "name": "older",
          "legacy_flag": true
        }
        """;

    private const string UpperCaseNameJson = """
        {
          "NAME": "shouting"
        }
        """;

    private const string NameOfTheWrongTypeJson = """
        {
          "name": 5
        }
        """;

    private DefaultResourceUpgrader<ProtocolTestObject> _upgrader;

    [SetUp]
    public void SetUp()
    {
        _upgrader = new DefaultResourceUpgrader<ProtocolTestObject>(new DefaultDynamicValueSerializer(), new TerraformAttributeResolver());
    }

    private static ReadOnlyMemory<byte> Bytes(string json) => Encoding.UTF8.GetBytes(json);

    private static string ExpectedUnknownVersionMessage(string typeName, long storedVersion, long currentVersion) =>
        $"The stored state of {typeName} has schema version {storedVersion}, but this provider supports schema versions 0 to {currentVersion}. Use a provider version that supports schema version {storedVersion}.";

    [Test]
    public async Task UpgradeResourceStateAsync_ForTheCurrentVersion_KeepsTheState()
    {
        ProtocolTestObject upgraded = await _upgrader.UpgradeResourceStateAsync(CurrentSchemaVersion, Bytes(CurrentJson));

        Assert.That((upgraded.Id, upgraded.Name), Is.EqualTo(("abc", "current")));
    }

    [Test]
    public async Task UpgradeResourceStateAsync_ForAnOlderVersionWithFewerFields_LeavesTheNewFieldsUnset()
    {
        ProtocolTestObject upgraded = await _upgrader.UpgradeResourceStateAsync(OlderSchemaVersion, Bytes(OlderJson));

        Assert.That((upgraded.Id, upgraded.Name), Is.EqualTo((null as string, "older")));
    }

    [Test]
    public async Task UpgradeResourceStateAsync_ForAnOlderVersionWithARemovedField_IgnoresThatField()
    {
        ProtocolTestObject upgraded = await _upgrader.UpgradeResourceStateAsync(OlderSchemaVersion, Bytes(OlderJsonWithARemovedField));

        Assert.That(upgraded.Name, Is.EqualTo("older"));
    }

    [Test]
    public async Task UpgradeResourceStateAsync_ForAPropertyNameInAnotherCase_ReadsItCaseInsensitively()
    {
        ProtocolTestObject upgraded = await _upgrader.UpgradeResourceStateAsync(CurrentSchemaVersion, Bytes(UpperCaseNameJson));

        Assert.That(upgraded.Name, Is.EqualTo("shouting"));
    }

    [TestCase(NewerSchemaVersion)]
    [TestCase(UnknownSchemaVersion)]
    [TestCase(NegativeSchemaVersion)]
    public void UpgradeResourceStateAsync_ForAVersionTheProviderDoesNotSupport_ThrowsWithTheTypeAndBothVersions(long storedVersion)
    {
        TerraformResourceProviderException exception = Assert.ThrowsAsync<TerraformResourceProviderException>(
            async () => await _upgrader.UpgradeResourceStateAsync(storedVersion, Bytes(CurrentJson)));

        Assert.That(exception.Message, Is.EqualTo(ExpectedUnknownVersionMessage(nameof(ProtocolTestObject), storedVersion, CurrentSchemaVersion)));
    }

    [Test]
    public async Task UpgradeResourceStateAsync_ForATypeWithoutASchemaVersion_TreatsVersionZeroAsCurrent()
    {
        DefaultResourceUpgrader<UnversionedTestObject> upgrader = new DefaultResourceUpgrader<UnversionedTestObject>(new DefaultDynamicValueSerializer(), new TerraformAttributeResolver());

        UnversionedTestObject upgraded = await upgrader.UpgradeResourceStateAsync(UnversionedCurrentSchemaVersion, Bytes(CurrentJson));

        Assert.That(upgraded.Name, Is.EqualTo("current"));
    }

    [Test]
    public void UpgradeResourceStateAsync_ForATypeWithoutASchemaVersionAndANewerVersion_Throws()
    {
        DefaultResourceUpgrader<UnversionedTestObject> upgrader = new DefaultResourceUpgrader<UnversionedTestObject>(new DefaultDynamicValueSerializer(), new TerraformAttributeResolver());

        TerraformResourceProviderException exception = Assert.ThrowsAsync<TerraformResourceProviderException>(
            async () => await upgrader.UpgradeResourceStateAsync(UnversionedNewerSchemaVersion, Bytes(CurrentJson)));

        Assert.That(exception.Message, Is.EqualTo(ExpectedUnknownVersionMessage(nameof(UnversionedTestObject), UnversionedNewerSchemaVersion, UnversionedCurrentSchemaVersion)));
    }

    [Test]
    public void UpgradeResourceStateAsync_ForJsonThatIsNull_ThrowsInvalidOperation()
    {
        InvalidOperationException exception = Assert.ThrowsAsync<InvalidOperationException>(() => _upgrader.UpgradeResourceStateAsync(CurrentSchemaVersion, Bytes("null")));

        Assert.That(exception.Message, Is.EqualTo("Invalid Json provided"));
    }

    [Test]
    public void UpgradeResourceStateAsync_ForEmptyState_ThrowsAJsonException()
    {
        Assert.Throws<JsonException>(() => _upgrader.UpgradeResourceStateAsync(CurrentSchemaVersion, ReadOnlyMemory<byte>.Empty));
    }

    [Test]
    public void UpgradeResourceStateAsync_ForJsonThatIsNotJson_ThrowsAJsonException()
    {
        Assert.Throws<JsonException>(() => _upgrader.UpgradeResourceStateAsync(CurrentSchemaVersion, Bytes("{not json")));
    }

    [Test]
    public void UpgradeResourceStateAsync_ForAFieldOfTheWrongType_ThrowsAJsonException()
    {
        Assert.Throws<JsonException>(() => _upgrader.UpgradeResourceStateAsync(CurrentSchemaVersion, Bytes(NameOfTheWrongTypeJson)));
    }

    [Test]
    public void DependencyInjection_ResolvesTheDefaultUpgraderForAnyResourceType()
    {
        ServiceProvider services = new ServiceCollection()
            .AddTerraformPluginCore()
            .BuildServiceProvider();

        IResourceUpgrader<ProtocolTestObject> upgrader = services.GetRequiredService<IResourceUpgrader<ProtocolTestObject>>();

        Assert.That(upgrader, Is.TypeOf<DefaultResourceUpgrader<ProtocolTestObject>>());
    }
}
