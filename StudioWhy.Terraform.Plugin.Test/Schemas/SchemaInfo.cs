using System.Collections.Generic;
using System.Linq;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

/// <summary>
/// The top level of a schema, the same for tfplugin5 and tfplugin6.
/// </summary>
internal record SchemaInfo(long Version, IReadOnlyList<SchemaAttributeInfo> Attributes)
{
    public SchemaAttributeInfo Attribute(string name) => Attributes.Single(x => x.Name == name);
}
