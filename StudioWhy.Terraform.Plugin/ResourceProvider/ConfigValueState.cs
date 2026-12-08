namespace StudioWhy.Terraform.Plugin.ResourceProvider;

/// <summary>
/// What the Terraform configuration holds for one attribute when a plan is made.
/// </summary>
public enum ConfigValueState
{
    /// <summary>
    /// The attribute is not set in the configuration, or it is set to null.
    /// </summary>
    Null,

    /// <summary>
    /// The configuration holds a value for the attribute.
    /// </summary>
    Known,

    /// <summary>
    /// The configuration refers to a value that is only known after an apply, such as a computed attribute of a resource that is not created yet.
    /// </summary>
    Unknown,
}
