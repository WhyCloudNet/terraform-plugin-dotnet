#!/bin/bash
# Checks that a new class library restores and builds against the packages in $PACKAGE_DIR at version $VERSION.
# Uses $RUNNER_TEMP for scratch space.
set -euo pipefail
consumer="$RUNNER_TEMP/package-consumer"
rm -rf "$consumer"
mkdir -p "$consumer"
cd "$consumer"
dotnet new classlib --name PackageConsumer --output . --framework net11.0
dotnet new nugetconfig
dotnet nuget add source "$PACKAGE_DIR" --name release-artifacts --configfile nuget.config
dotnet add package StudioWhy.Terraform.Plugin --version "$VERSION" --no-restore
dotnet add package StudioWhy.Terraform.Plugin.Testing --version "$VERSION" --no-restore
cat > Consumer.cs <<'EOF'
namespace PackageConsumer;

public static class Consumer
{
    public static System.Type HostOptions => typeof(StudioWhy.Terraform.Plugin.TerraformPluginHostOptions);

    public static System.Type TestHost => typeof(StudioWhy.Terraform.Plugin.Testing.TerraformTestHost);
}
EOF
dotnet restore --packages "$consumer/packages"
dotnet build --no-restore --nologo
grep -oE '"StudioWhy\.Terraform\.Plugin(\.Annotations|\.Testing)?/[^"]+"' obj/project.assets.json | sort -u
