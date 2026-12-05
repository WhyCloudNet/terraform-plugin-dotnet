using System.Collections.Generic;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// The addresses a started server reports, set by the test instead of by Kestrel.
/// </summary>
internal sealed class FakeServerAddressesFeature : IServerAddressesFeature
{
    public ICollection<string> Addresses { get; } = new List<string>();

    public bool PreferHostingUrls { get; set; }
}
