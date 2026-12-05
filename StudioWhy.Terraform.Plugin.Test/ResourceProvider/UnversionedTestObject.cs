namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// A resource type without a <c>SchemaVersion</c> attribute.
/// </summary>
public class UnversionedTestObject
{
    public string Name { get; set; }
}
