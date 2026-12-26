namespace StudioWhy.Terraform.Plugin.Annotations.Attributes;

/// <summary>
/// Indicates that changing the value of the attribute cannot be done in place, so Terraform plans a replace
/// ("must be replaced") instead of an update. Only top-level attributes of a resource are supported.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class RequiresReplaceAttribute : Attribute
{
}
