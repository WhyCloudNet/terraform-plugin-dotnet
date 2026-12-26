namespace StudioWhy.Terraform.Plugin.Annotations.Attributes;

/// <summary>
/// Indicates that a value is sensitive, and won't be displayed in Terraform.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class SensitiveAttribute : Attribute
{
}
