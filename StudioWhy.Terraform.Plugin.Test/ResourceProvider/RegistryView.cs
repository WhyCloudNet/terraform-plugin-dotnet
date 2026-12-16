using System;
using System.Collections.Generic;

namespace StudioWhy.Terraform.Plugin.Test.ResourceProvider;

/// <summary>
/// What the tests look at in a registry: the names, the types and the schema attribute names, the same for tfplugin5 and tfplugin6.
/// </summary>
internal sealed record RegistryView(
    IReadOnlyDictionary<string, Type> ResourceTypes,
    IReadOnlyDictionary<string, Type> DataSourceTypes,
    IReadOnlyDictionary<string, IReadOnlyList<string>> ResourceAttributes,
    IReadOnlyDictionary<string, IReadOnlyList<string>> DataSourceAttributes);
