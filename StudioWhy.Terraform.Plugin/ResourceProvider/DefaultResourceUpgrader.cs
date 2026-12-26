using StudioWhy.Terraform.Plugin.Schemas.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// Default implementation of a resource upgrader. State of the current schema version, or of an older one, is read
/// from JSON into the latest schema. State of a newer or negative schema version is rejected with a clear error.
/// </summary>
public sealed class DefaultResourceUpgrader<T> : IResourceUpgrader<T>
{
    /// <summary>
    /// The schema version of a resource type without a <c>SchemaVersion</c> attribute, the same default the schema builder uses.
    /// </summary>
    public const long DefaultSchemaVersion = 0;

    private const long OldestSchemaVersion = 0;
    private const string InvalidJsonMessage = "Invalid Json provided";
    private const string UnknownVersionMessage = "The stored state of {0} has schema version {1}, but this provider supports schema versions {2} to {3}. Use a provider version that supports schema version {1}.";

    private readonly IDynamicValueSerializer _serializer;
    private readonly long _currentSchemaVersion;

    public DefaultResourceUpgrader(IDynamicValueSerializer serializer, ITerraformAttributeResolver attributeResolver)
    {
        _serializer = serializer;
        _currentSchemaVersion = attributeResolver.GetSchemaVersion(typeof(T)) ?? DefaultSchemaVersion;
    }

    public Task<T> UpgradeResourceStateAsync(long schemaVersion, ReadOnlyMemory<byte> json)
    {
        if (schemaVersion < OldestSchemaVersion || schemaVersion > _currentSchemaVersion)
        {
            throw new TerraformResourceProviderException(string.Format(UnknownVersionMessage, typeof(T).Name, schemaVersion, OldestSchemaVersion, _currentSchemaVersion));
        }

        return Task.FromResult(_serializer.DeserializeJson<T>(json) ?? throw new InvalidOperationException(InvalidJsonMessage));
    }
}
