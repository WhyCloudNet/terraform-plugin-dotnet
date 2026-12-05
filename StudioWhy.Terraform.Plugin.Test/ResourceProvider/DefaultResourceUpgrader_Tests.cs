using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.ResourceProvider;
using StudioWhy.Terraform.Plugin.Serialization;
using StudioWhy.Terraform.Plugin.Test.Services;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

[TestFixture(Category = TestCategory.Unit)]
internal class DefaultResourceUpgrader_Tests
{
    private const long CurrentSchemaVersion = 1;
    private const long OlderSchemaVersion = 0;
    private const long UnknownSchemaVersion = 99;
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
        _upgrader = new DefaultResourceUpgrader<ProtocolTestObject>(new DefaultDynamicValueSerializer());
    }

    private static ReadOnlyMemory<byte> Bytes(string json) => Encoding.UTF8.GetBytes(json);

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

    [Test]
    public async Task UpgradeResourceStateAsync_ForAnUnknownVersion_IgnoresTheVersionAndReadsTheJson()
    {
        // Characterizes today's behavior, not the intended contract: the default upgrader never looks at the version number.
        ProtocolTestObject upgraded = await _upgrader.UpgradeResourceStateAsync(UnknownSchemaVersion, Bytes(CurrentJson));

        Assert.That(upgraded.Name, Is.EqualTo("current"));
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
