#!/bin/bash
# Checks that a new class library restores and builds against the packages in $PACKAGE_DIR at version $VERSION.
# Uses $RUNNER_TEMP for scratch space.
set -euo pipefail
plugin_id=StudioWhy.Terraform.Plugin
annotations_id=StudioWhy.Terraform.Plugin.Annotations
testing_id=StudioWhy.Terraform.Plugin.Testing
consumer="$RUNNER_TEMP/package-consumer"
rm -rf "$consumer"
mkdir -p "$consumer"
cd "$consumer"
dotnet new classlib --name PackageConsumer --output . --framework net11.0
dotnet new nugetconfig
dotnet nuget add source "$PACKAGE_DIR" --name release-artifacts --configfile nuget.config
dotnet add package "$plugin_id" --version "$VERSION" --no-restore
dotnet add package "$testing_id" --version "$VERSION" --no-restore
dotnet restore --packages "$consumer/packages"
dotnet build --no-restore --nologo
plugin_re=${plugin_id//./\\.}
annotations_re=${annotations_id//./\\.}
testing_re=${testing_id//./\\.}
grep -oE "\"(${plugin_re}|${annotations_re}|${testing_re})/[^\"]+\"" obj/project.assets.json | sort -u
