namespace StudioWhy.Terraform.Plugin.Testing;

/// <summary>
/// The NUnit category names for the tiers of tests in this repository.
/// </summary>
public static class TestCategory
{
    /// <summary>
    /// Tests that need no network, no secret, no container and no terraform binary.
    /// </summary>
    public const string Unit = "Unit";

    /// <summary>
    /// Tests that need only a local terraform or tofu binary.
    /// </summary>
    public const string Terraform = "Terraform";
}
