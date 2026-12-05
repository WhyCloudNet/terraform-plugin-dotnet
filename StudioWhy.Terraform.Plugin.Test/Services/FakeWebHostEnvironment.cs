using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// A hosting environment with a name set by the test and no files.
/// </summary>
internal sealed class FakeWebHostEnvironment : IWebHostEnvironment
{
    public string ApplicationName { get; set; } = "StudioWhy.Terraform.Plugin.Test";

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

    public string ContentRootPath { get; set; } = string.Empty;

    public string EnvironmentName { get; set; } = "Production";

    public string WebRootPath { get; set; } = string.Empty;

    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
}
