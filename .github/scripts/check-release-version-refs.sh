#!/bin/bash
# Checks that get-release-version.sh reads the release tag from $RELEASE_REF while $GITHUB_REF is a branch,
# and that an empty $RELEASE_REF falls back to the version for the branch in $GITHUB_REF.
# Run from the repository root.
set -euo pipefail

script_dir=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)

expect_version() {
  local description=$1 expected=$2 actual=$3
  if [ "$actual" != "$expected" ]; then
    echo "::error::$description printed '$actual', expected '$expected'"
    exit 1
  fi
  echo "$description printed $actual"
}

tag_version=$(GITHUB_REF=refs/heads/master RELEASE_REF=refs/tags/v1.2.3 bash "$script_dir/get-release-version.sh")
expect_version "RELEASE_REF=refs/tags/v1.2.3 with GITHUB_REF=refs/heads/master" "1.2.3" "$tag_version"

# The branch version is the development version in the projects, read without get-release-version.sh.
project=StudioWhy.Terraform.Plugin
branch_version=$(dotnet msbuild "$project/$project.csproj" -nologo -getProperty:Version | tr -d '\r')
if [ -z "$branch_version" ]; then
  echo "::error::$project/$project.csproj has an empty <Version>."
  exit 1
fi
fallback_version=$(GITHUB_REF=refs/heads/master RELEASE_REF= bash "$script_dir/get-release-version.sh")
expect_version "An empty RELEASE_REF with GITHUB_REF=refs/heads/master" "$branch_version" "$fallback_version"
