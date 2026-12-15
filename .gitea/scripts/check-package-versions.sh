#!/bin/bash
# Checks that the packed packages in $PACKAGE_DIR have one version, that it matches version.json, and that it fits
# the ref in $GITHUB_REF. Writes version=<version> to $GITHUB_OUTPUT. Run from the repository root.
set -euo pipefail
plugin_id=StudioWhy.Terraform.Plugin
annotations_id=StudioWhy.Terraform.Plugin.Annotations
testing_id=StudioWhy.Terraform.Plugin.Testing
major_minor=$(jq -r '.version | capture("^(?<major_minor>[0-9]+\\.[0-9]+)").major_minor' version.json)
versions=""
for id in "$plugin_id" "$annotations_id" "$testing_id"; do
  nupkg=$(find "$PACKAGE_DIR" -maxdepth 1 -regextype posix-extended -regex ".*/$id\.[0-9]+\.[^/]*\.nupkg")
  if [ "$(echo "$nupkg" | grep -c .)" -ne 1 ]; then
    echo "::error::Expected one $id .nupkg, found: $nupkg"
    exit 1
  fi
  version=$(basename "$nupkg" .nupkg)
  version=${version#"$id."}
  if [ -f "$PACKAGE_DIR/$id.$version.snupkg" ]; then
    echo "$id $version (.nupkg and .snupkg)"
  else
    echo "::error::$id.$version.snupkg is missing"
    exit 1
  fi
  versions="$versions$version"$'\n'
done
if [ "$(printf '%s' "$versions" | sort -u | grep -c .)" -ne 1 ]; then
  echo "::error::The packages have different versions: $(echo $versions)"
  exit 1
fi
version=$(printf '%s' "$versions" | head -n 1)
case "$version" in
  "$major_minor".*) ;;
  *) echo "::error::Version $version does not match version.json ($major_minor)"; exit 1 ;;
esac
# Nerdbank.GitVersioning decides what a public release is, from publicReleaseRefSpec in version.json.
public_release=$(dotnet msbuild "$plugin_id/$plugin_id.csproj" -nologo -t:GetBuildVersion -getProperty:PublicRelease)
echo "PublicRelease for $GITHUB_REF is $public_release"
case "$public_release" in
  True)
    case "$version" in
      *-g*) echo "::error::Version $version has a git-hash suffix, but $GITHUB_REF is a public release ref"; exit 1 ;;
    esac
    ;;
  False) ;;
  *) echo "::error::Could not read PublicRelease from Nerdbank.GitVersioning (got '$public_release')"; exit 1 ;;
esac
case "$GITHUB_REF" in
  refs/tags/v*)
    tag_major_minor=$(echo "${GITHUB_REF#refs/tags/v}" | cut -d. -f1-2)
    if [ "$tag_major_minor" != "$major_minor" ]; then
      echo "::error::Tag $GITHUB_REF does not match version.json ($major_minor)"
      exit 1
    fi
    ;;
esac
echo "version=$version" >> "$GITHUB_OUTPUT"
echo "All three packages are version $version"
