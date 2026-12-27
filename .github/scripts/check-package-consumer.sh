#!/bin/bash
# Checks that a new class library restores and builds against the packages in $PACKAGE_DIR at version $VERSION,
# and receives the plugin's default serilog.json in its build output.
# Uses $RUNNER_TEMP for scratch space. PACKAGE_IDS lists the plugin, annotations and testing package ids.
set -euo pipefail
read -r plugin_id annotations_id testing_id <<< "${PACKAGE_IDS:?}"
script_dir=$(cd "$(dirname "$0")" && pwd)
repo_root=$(cd "$script_dir/../.." && pwd)
expected_serilog="$repo_root/$plugin_id/serilog.json"
consumer="$RUNNER_TEMP/package-consumer"
rm -rf "$consumer"
mkdir -p "$consumer"
cd "$consumer"
dotnet new classlib --name PackageConsumer --output . --framework net11.0
dotnet new nugetconfig
dotnet nuget add source "$PACKAGE_DIR" --name release-artifacts --configfile nuget.config
dotnet add package "$plugin_id" --version "$VERSION" --no-restore
dotnet add package "$testing_id" --version "$VERSION" --no-restore
cp "$script_dir/package-consumer/Consumer.cs" Consumer.cs
dotnet restore --packages "$consumer/packages"
dotnet build --no-restore --nologo
framework=$(dotnet msbuild PackageConsumer.csproj -nologo -getProperty:TargetFramework | tr -d '\r')
output_serilog="bin/Debug/$framework/serilog.json"
if ! cmp -s "$expected_serilog" "$output_serilog"; then
  echo "::error::Expected $output_serilog to match $expected_serilog"
  exit 1
fi
echo "Consumer output contains matching $output_serilog"
plugin_re=${plugin_id//./\\.}
annotations_re=${annotations_id//./\\.}
testing_re=${testing_id//./\\.}
grep -oE "\"(${plugin_re}|${annotations_re}|${testing_re})/[^\"]+\"" obj/project.assets.json | sort -u
