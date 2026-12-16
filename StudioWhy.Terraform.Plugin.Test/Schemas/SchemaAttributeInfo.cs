namespace StudioWhy.Terraform.Plugin.Test.Schemas;

/// <summary>
/// One attribute of a schema, the same for tfplugin5 and tfplugin6.
/// </summary>
internal record SchemaAttributeInfo(string Name, string TypeJson, string Description, bool Required, bool Optional, bool Computed, bool Sensitive, bool Deprecated);
