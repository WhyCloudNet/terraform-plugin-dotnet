TerraformPluginDotNet
=====================

Write custom Terraform providers in C#. See the samples directory for an example provider.

## Packages

| Package | Description |
|---------|-------------|
| [`StudioWhy.Terraform.Plugin`](StudioWhy.Terraform.Plugin/) | Hosts Terraform providers and maps C# classes to Terraform resources and data sources. |
| [`StudioWhy.Terraform.Plugin.Annotations`](StudioWhy.Terraform.Plugin.Annotations/) | Attributes that describe Terraform provider schemas. |
| [`StudioWhy.Terraform.Plugin.Testing`](StudioWhy.Terraform.Plugin.Testing/) | Support for writing functional tests for Terraform providers with NUnit. |

### Installing from NuGet.org

The packages are published to [NuGet.org](https://www.nuget.org/). No authentication or extra package
source is needed, because NuGet.org is a default source:

```bash
dotnet add package StudioWhy.Terraform.Plugin
dotnet add package StudioWhy.Terraform.Plugin.Annotations
dotnet add package StudioWhy.Terraform.Plugin.Testing
```

### Installing from GitHub Packages

The packages are published to [GitHub Packages](https://github.com/orgs/WhyCloudNet/packages) at
`https://nuget.pkg.github.com/WhyCloudNet/index.json`.

GitHub's NuGet registry requires authentication for consumers, even for public packages. Authenticate with a
GitHub personal access token (classic) with the `read:packages` scope (or `GITHUB_TOKEN` in GitHub Actions):

```bash
dotnet nuget add source "https://nuget.pkg.github.com/WhyCloudNet/index.json" \
  --name github-whycloudnet \
  --username YOUR_GITHUB_USERNAME \
  --password YOUR_GITHUB_PAT \
  --store-password-in-clear-text
```

> **Warning:** `--store-password-in-clear-text` saves your GitHub PAT unencrypted in `NuGet.Config` (required outside Windows DPAPI). Limit the token strictly to the `read:packages` scope, or use environment-variable substitution in `NuGet.Config` instead of storing the token directly.

Then install the packages you need:

```bash
dotnet add package StudioWhy.Terraform.Plugin
dotnet add package StudioWhy.Terraform.Plugin.Annotations
dotnet add package StudioWhy.Terraform.Plugin.Testing
```

### Building from source

Build and pack the libraries from source with the .NET 11 SDK:

```bash
dotnet build StudioWhy.Terraform.Plugin.slnx -c Release
dotnet pack StudioWhy.Terraform.Plugin/StudioWhy.Terraform.Plugin.csproj -c Release --no-build --output artifacts/packages
dotnet pack StudioWhy.Terraform.Plugin.Annotations/StudioWhy.Terraform.Plugin.Annotations.csproj -c Release --no-build --output artifacts/packages
dotnet pack StudioWhy.Terraform.Plugin.Testing/StudioWhy.Terraform.Plugin.Testing.csproj -c Release --no-build --output artifacts/packages
```

Alternatively, reference the projects directly, as the samples do.

## Branches and releases

`master` is the default branch for development and releases.

Push a tag named `vX.Y.Z` (for example, `v0.2.0`) — or manually trigger the
[release workflow](.github/workflows/release.yaml) against a `v*` tag — to build all three packages with version
`X.Y.Z`. Prerelease tags such as `v0.2.0-beta.1` produce the corresponding prerelease version (`0.2.0-beta.1`).
The release workflow fails on malformed tags and checks that every package matches the tag and restores in a clean
consumer project before attaching the `.nupkg` and `.snupkg` files to the GitHub release and publishing the
`.nupkg` files to GitHub Packages. After the GitHub Packages publishing succeeds, the
[NuGet.org release workflow](.github/workflows/release-nuget.yaml) publishes the same `.nupkg` files and their
`.snupkg` symbol packages to NuGet.org, using trusted publishing. Manually running the release workflow against a branch performs a dry run
without creating a release or publishing packages.

Builds without a release tag use the development prerelease version `0.2.0-dev`. To build and pack a specific
version locally, pass the same `-p:Version=X.Y.Z` argument to each `dotnet build`, `dotnet test`, and `dotnet pack`
command.

## Features

Currently supports functionality for:

- Provider configuration
- Resources:
  - Create
  - Read
  - Update
  - Delete
  - Import
  - Schema upgrade
- Data sources

The following attributes are in the `StudioWhy.Terraform.Plugin.Annotations.Attributes` namespace:

| Attribute | Purpose |
|-----------|---------|
| `[SchemaVersion]` | Sets the version of a resource schema to allow version upgrades. |
| `[Required]` | Marks a property as required. |
| `[Computed]` | Marks a value as "known after apply". |
| `[Sensitive]` | Marks a value as sensitive so that Terraform does not display it. |
| `[RequiresReplace]` | Marks a top-level resource attribute whose change requires replacing the resource. |
| `[TerraformTypeOverride]` | Overrides the Terraform type of a property or type. |

## Samples

- [SampleProvider](Samples/SampleProvider/): a resource provider that creates files with specified text content, with optional provider configuration.
- [DataSourceProvider](Samples/DataSourceProvider/): a basic data source provider.
- [SchemaUpgrade](Samples/SchemaUpgrade/): versioned resource schemas and upgrading from an older schema to the latest version.

## Usage

### Defining Resources

To define a custom Terraform resource, create a class to represent the resource. For example,
[`SampleFileResource`](Samples/SampleProvider/SampleProvider/SampleFileResource.cs):

```csharp
using System.ComponentModel;
using MessagePack;
using StudioWhy.Terraform.Plugin.Annotations.Attributes;
using StudioWhy.Terraform.Plugin.Serialization;

namespace SampleProvider;

[SchemaVersion(1)]
[MessagePackObject]
public class SampleFileResource
{
    [Key("id")]
    [Computed(typeof(ComputedStringValueFormatter))]
    [Description("Unique ID for this resource.")]
    public string? Id { get; set; }

    [Key("path")]
    [Description("Path to the file.")]
    [Required]
    public string Path { get; set; } = string.Empty;

    [Key("content")]
    [Description("Contents of the file.")]
    [Required]
    public string Content { get; set; } = string.Empty;
}
```

Please note:

1. The class must be serializable as MessagePack. The plugin uses MessagePack 4, so a custom formatter implements
   `IMessagePackFormatter<TWriteBuffer, TReadBuffer, T>`, and a `[MessagePackFormatter]`, `[Computed]` or
   `[TerraformTypeOverride]` attribute names a `MessagePackFormatterFactory` or a formatter left open over its buffer types,
   such as `typeof(MyFormatter<,>)`. `[TerraformTypeOverride]` takes the formatter first and the Terraform type as the named
   `TerraformType`, for example `[TerraformTypeOverride(typeof(MyFormatter<,>), TerraformType = typeof(string))]`.
2. The class must be serializable by `System.Text.Json`.
    - For multi-word property names, use `JsonPropertyName` from `System.Text.Json.Serialization` to match the snake case name used in `[Key]`.

Implement `IResourceProvider<T>` from `StudioWhy.Terraform.Plugin.ResourceProvider` for the resource:

```csharp
using System.Threading.Tasks;
using StudioWhy.Terraform.Plugin.ResourceProvider;

public class MyResourceProvider : IResourceProvider<MyResource>
{
    public Task<MyResource> PlanAsync(MyResource? prior, MyResource proposed)
    {
        return Task.FromResult(proposed);
    }

    // Also implement CreateAsync, ReadAsync, UpdateAsync, DeleteAsync and ImportAsync.
}
```

See [`SampleFileResourceProvider`](Samples/SampleProvider/SampleProvider/SampleFileResourceProvider.cs) for a full implementation.

### Hosting a Provider

Run the provider with `TerraformPluginHost.RunAsync`, registering its services and resource types.
For example, [`Samples/SampleProvider/SampleProvider/Program.cs`](Samples/SampleProvider/SampleProvider/Program.cs):

```csharp
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using StudioWhy.Terraform.Plugin;
using StudioWhy.Terraform.Plugin.ResourceProvider;

namespace SampleProvider;

class Program
{
    static Task Main(string[] args)
    {
        // Use the default plugin host that takes care of certificates and hosting the Grpc services.

        return TerraformPluginHost.RunAsync(args, "example.com/example/sampleprovider", (services, registry) =>
        {
            services.AddSingleton<SampleConfigurator>();
            services.AddTerraformProviderConfigurator<Configuration, SampleConfigurator>();
            services.AddSingleton<IResourceProvider<SampleFileResource>, SampleFileResourceProvider>();
            registry.RegisterResource<SampleFileResource>("sampleprovider_file");
        });
    }
}
```

### Usage In Terraform

This section explains how to use the `Samples/SampleProvider` project with
Terraform. To define your own provider and resource types, create your own
project following the same structure as SampleProvider.

CI tests this library with Terraform 1.9.8 and 1.17.3, and with OpenTofu 1.13.11.

1. In the `Samples/SampleProvider/SampleProvider` directory, publish a self-contained single-file binary:

```bash
dotnet publish -r linux-x64 --self-contained -c Release -p:PublishSingleFile=true
```

2. Copy the binary built above, and `serilog.json` to your Terraform plugins directory:

```bash
# Create plugin directory
mkdir -p ~/.terraform.d/plugins/example.com/example/sampleprovider/1.0.0/linux_amd64/

# Copy binary
cp ./bin/Release/net11.0/linux-x64/publish/terraform-provider-sampleprovider ~/.terraform.d/plugins/example.com/example/sampleprovider/1.0.0/linux_amd64/terraform-provider-sampleprovider

# Copy log config
cp ./bin/Release/net11.0/linux-x64/publish/serilog.json ~/.terraform.d/plugins/example.com/example/sampleprovider/1.0.0/linux_amd64/serilog.json
```

3. Create a new Terraform project or open an existing one. The remaining commands
   are run in this directory.

4. Add to `versions.tf`:

```hcl
terraform {
  required_providers {
    sampleprovider = {
      source = "example.com/example/sampleprovider"
      version = "1.0.0"
    }
  }
}
```

5. Add to `providers.tf`:

```hcl
provider "sampleprovider" {}
```

   The provider can optionally be configured to prepend a fixed header to every file:

```hcl
provider "sampleprovider" {
  file_header = "# File Header"
}
```

6. Define a resource in `sample.tf`:

```hcl
resource "sampleprovider_file" "demo_file" {
  path = "/tmp/file.txt"
  content = "this is a test"
}
```

7. Initialize Terraform with the new plugin: `terraform init`
8. Run `terraform apply`
9. The file at `/tmp/file.txt` should contain the contents `this is a test`

See `log.txt` in your working directory for troubleshooting.

## Debugging

Terraform can attach to an already started provider by making use of debug mode,
which allows debugging in Visual Studio. To do this, start the SampleProvider
project with the `--DebugMode=true` argument. By default, this will also cause
log messages to be written to the console in addition to a file.

```bash
dotnet run --project Samples/SampleProvider/SampleProvider -- --DebugMode=true
```

Once started, it will output the `TF_REATTACH_PROVIDERS` environment variable that can be used to
instruct Terraform to connect to this already running provider.

For more information, see
[Running Terraform With A Provider in Debug Mode](https://www.terraform.io/docs/extend/debugging.html#running-terraform-with-a-provider-in-debug-mode).

## Testing

Run the unit tests from the repository root:

```bash
dotnet test StudioWhy.Terraform.Plugin.slnx --filter "Category!=Container&Category!=Vm&Category!=Cloud&Category!=Functional&Category!=Terraform"
```

Tests that involve running Terraform are marked with `Category=Terraform`. To run
these tests, you will need to have Terraform or OpenTofu installed and set the environment
variable `TF_PLUGIN_DOTNET_TEST_TF_BIN` to the path of the `terraform` or `tofu` binary.
These tests are skipped when the variable is not set.

For example:

```bash
TF_PLUGIN_DOTNET_TEST_TF_BIN=/usr/bin/terraform dotnet test StudioWhy.Terraform.Plugin.slnx --filter Category=Terraform
```

In Visual Studio, you can create a `test.runsettings` file to do this:

```xml
<?xml version="1.0" encoding="utf-8"?>
<RunSettings>
  <RunConfiguration>
    <EnvironmentVariables>
      <TF_PLUGIN_DOTNET_TEST_TF_BIN>C:\Path\To\terraform.exe</TF_PLUGIN_DOTNET_TEST_TF_BIN>
    </EnvironmentVariables>
  </RunConfiguration>
</RunSettings>
```

The `StudioWhy.Terraform.Plugin.Testing` package can be used to help with writing
tests for custom providers. See [`Samples/SampleProvider/SampleProvider.Test`](Samples/SampleProvider/SampleProvider.Test/).

## Contributing

Follow the C# style guide in [STYLEGUIDE.md](STYLEGUIDE.md) when changing code in this repository.

## Attribution

This project is based on [TerraformPluginDotNet](https://github.com/SamuelFisher/TerraformPluginDotNet),
originally created by Samuel Fisher. For background on the original project, see his blog post
[Writing a Terraform Provider in C#](https://samuelfisher.co.uk/2021/01/terraform-provider-csharp).

This project is licensed under the MIT License. See [LICENSE](LICENSE).

- Copyright © 2021 Samuel Fisher
- Copyright © 2026 StudioWhy
