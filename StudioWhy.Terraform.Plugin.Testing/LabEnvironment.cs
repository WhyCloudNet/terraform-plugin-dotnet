using System;
using NUnit.Framework;

namespace StudioWhy.Terraform.Plugin.Testing;

/// <summary>
/// The environment variables that describe the lab SSH host, and the rule that skips a test when one is unset.
/// </summary>
public static class LabEnvironment
{
    /// <summary>
    /// The environment variable that holds the lab SSH host.
    /// </summary>
    public const string Host = "WHYCLOUD_LAB_SSH_HOST";

    /// <summary>
    /// The environment variable that holds the lab SSH port.
    /// </summary>
    public const string Port = "WHYCLOUD_LAB_SSH_PORT";

    /// <summary>
    /// The environment variable that holds the lab SSH user.
    /// </summary>
    public const string User = "WHYCLOUD_LAB_SSH_USER";

    /// <summary>
    /// The environment variable that holds the lab SSH key.
    /// </summary>
    public const string Key = "WHYCLOUD_LAB_SSH_KEY";

    /// <summary>
    /// The environment variable that a run sets to 1 when it explicitly requires the lab SSH tests, such as the CI job.
    /// NUnit does not tell a test which filter was used, so the run says so itself.
    /// </summary>
    public const string Required = "WHYCLOUD_LAB_REQUIRED";

    private const string RequiredValue = "1";

    private const string SkipMessage = "{0} is not set, so the lab SSH tests are skipped.";
    private const string FailMessage = "{0} is not set, but {1}={2} requires the lab SSH tests to run.";

    private static readonly string[] AllVariables =
    [
        Host,
        Port,
        User,
        Key,
    ];

    /// <summary>
    /// Skips the calling test or fixture with a message when any lab variable is unset or empty, or fails it when
    /// <see cref="Required"/> is 1. The message names the first variable that is unset, in the order host, port, user, key.
    /// </summary>
    public static void IgnoreUnlessConfigured()
    {
        foreach (string name in AllVariables)
        {
            Require(name);
        }
    }

    /// <summary>
    /// Returns the value of a lab variable, or skips the calling test or fixture when it is unset or empty, or fails it
    /// when <see cref="Required"/> is 1.
    /// </summary>
    /// <param name="name">The name of the environment variable.</param>
    /// <returns>The value of the variable.</returns>
    public static string Require(string name)
    {
        string value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrEmpty(value))
        {
            if (Environment.GetEnvironmentVariable(Required) == RequiredValue)
            {
                Assert.Fail(string.Format(FailMessage, name, Required, RequiredValue));
            }

            Assert.Ignore(string.Format(SkipMessage, name));
        }

        return value;
    }
}
