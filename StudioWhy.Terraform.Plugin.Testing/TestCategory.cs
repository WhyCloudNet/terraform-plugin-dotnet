namespace StudioWhy.Terraform.Plugin.Testing;

/// <summary>
/// The NUnit category names for the tiers of tests in this repository.
/// </summary>
public static class TestCategory
{
    /// <summary>
    /// Tests that need only a local terraform or tofu binary.
    /// </summary>
    public const string Terraform = "Terraform";
}
