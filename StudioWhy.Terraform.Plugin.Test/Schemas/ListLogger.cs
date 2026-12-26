using System.Collections.Generic;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

internal sealed class ListLogger
{
    public List<string> Warnings { get; } = new();
}
