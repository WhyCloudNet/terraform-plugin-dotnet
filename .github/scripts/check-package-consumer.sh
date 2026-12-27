#!/bin/bash
# Checks that a new class library restores, builds, and publishes against the packages in $PACKAGE_DIR at version $VERSION,
# receives the plugin's default serilog.json in both build and publish output, and keeps its own serilog.json when present.
# Uses $RUNNER_TEMP for scratch space. PACKAGE_IDS lists the plugin, annotations and testing package ids.
set -euo pipefail
read -r plugin_id annotations_id testing_id <<< "${PACKAGE_IDS:?}"
script_dir=$(cd "$(dirname "$0")" && pwd)
repo_root=$(cd "$script_dir/../.." && pwd)
expected_serilog="$repo_root/$plugin_id/serilog.json"
custom_serilog="$script_dir/package-consumer/custom-serilog.json"
consumer="$RUNNER_TEMP/package-consumer"
packages_cache="$consumer/packages"

assert_serilog_matches() {
  local expected="$1"
  local actual="$2"
  if ! cmp -s "$expected" "$actual"; then
    echo "::error::Expected $actual to match $expected"
    exit 1
  fi
}

rm -rf "$consumer"
mkdir -p "$consumer"
cd "$consumer"
dotnet new classlib --name PackageConsumer --output . --framework net11.0
dotnet new nugetconfig
dotnet nuget add source "$PACKAGE_DIR" --name release-artifacts --configfile nuget.config
dotnet add package "$plugin_id" --version "$VERSION" --no-restore
dotnet add package "$testing_id" --version "$VERSION" --no-restore
cp "$script_dir/package-consumer/Consumer.cs" Consumer.cs
dotnet restore --packages "$packages_cache"
dotnet build --no-restore --nologo
framework=$(dotnet msbuild PackageConsumer.csproj -nologo -getProperty:TargetFramework | tr -d '\r')
output_serilog="bin/Debug/$framework/serilog.json"
assert_serilog_matches "$expected_serilog" "$output_serilog"
echo "Consumer build output contains matching $output_serilog"

dotnet publish --no-restore --nologo -o "$consumer/publish"
published_serilog="$consumer/publish/serilog.json"
assert_serilog_matches "$expected_serilog" "$published_serilog"
echo "Consumer publish output contains matching $published_serilog"

plugin_re=${plugin_id//./\\.}
annotations_re=${annotations_id//./\\.}
testing_re=${testing_id//./\\.}
grep -oE "\"(${plugin_re}|${annotations_re}|${testing_re})/[^\"]+\"" obj/project.assets.json | sort -u

custom_consumer="$RUNNER_TEMP/package-consumer-custom"
rm -rf "$custom_consumer"
mkdir -p "$custom_consumer"
cd "$custom_consumer"
cp "$script_dir/package-consumer/CustomSerilogConsumer.csproj" CustomSerilogConsumer.csproj
cp "$script_dir/package-consumer/Consumer.cs" Consumer.cs
cp "$custom_serilog" serilog.json
dotnet new nugetconfig
dotnet nuget add source "$PACKAGE_DIR" --name release-artifacts --configfile nuget.config
dotnet add package "$plugin_id" --version "$VERSION" --no-restore
dotnet add package "$testing_id" --version "$VERSION" --no-restore
dotnet restore --packages "$packages_cache"
dotnet build --no-restore --nologo
custom_framework=$(dotnet msbuild CustomSerilogConsumer.csproj -nologo -getProperty:TargetFramework | tr -d '\r')
custom_output_serilog="bin/Debug/$custom_framework/serilog.json"
assert_serilog_matches "$custom_serilog" "$custom_output_serilog"
echo "Custom consumer build output kept its own $custom_output_serilog"

dotnet publish --no-restore --nologo -o "$custom_consumer/publish"
custom_published_serilog="$custom_consumer/publish/serilog.json"
assert_serilog_matches "$custom_serilog" "$custom_published_serilog"
echo "Custom consumer publish output kept its own $custom_published_serilog"
