namespace StudioWhy.Terraform.Plugin.Testing;

/// <summary>
/// The environment variable, test category and skip message shared by the tests that need a Terraform-compatible binary.
/// </summary>
public static class TerraformTestEnvironment
{
    /// <summary>
    /// The environment variable that holds the path of the terraform or tofu binary.
    /// </summary>
    public const string BinaryVariable = "TF_PLUGIN_DOTNET_TEST_TF_BIN";

    /// <summary>
    /// The NUnit category of the tests that need the binary.
    /// </summary>
    public const string Category = "Terraform";

    /// <summary>
    /// The message a test fixture reports when <see cref="BinaryVariable"/> is not set.
    /// </summary>
    public const string SkipMessage = BinaryVariable + " is not set, so the Terraform tests are skipped.";
}
