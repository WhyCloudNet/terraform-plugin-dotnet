namespace StudioWhy.Terraform.Plugin.Test.Services;

internal static class ProtocolTestData
{
    public const string ResourceTypeName = "protocol_test_resource";
    public const string DataSourceTypeName = "protocol_test_data_source";
    public const string UnknownTypeName = "protocol_test_unknown";

    public const string GeneratedId = "generated-id";
    public const string ImportedId = "imported-id";
    public const string PriorName = "prior";
    public const string PlannedName = "planned";
    public const string UpgradedName = "upgraded";
    public const string TerraformVersion = "1.9.8";

    public const string IdAttribute = "id";
    public const string NameAttribute = "name";

    public const long OldSchemaVersion = 0;
    public const long CurrentSchemaVersion = 1;
    public const long NewerSchemaVersion = 2;
    public const string OldName = "old";
    public const string OldStateJson = """
        {
          "name": "old"
        }
        """;

    /// <summary>
    /// The detail the services return for a type name that is not registered.
    /// </summary>
    public const string UnknownTypeDiagnostic = "Unknown type name.";

    public const string ProviderFailureMessage = "The test provider refused the request.";

    public const string UnexpectedFailureMessage = "The test provider broke in an unexpected way.";
}
