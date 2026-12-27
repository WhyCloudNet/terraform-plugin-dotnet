#!/bin/bash
# Prints the package version for the ref in $RELEASE_REF, or in $GITHUB_REF when $RELEASE_REF is not set.
# $RELEASE_REF lets a workflow_run, which runs on the default branch, check packages against the release tag.
# A tag vX.Y.Z or vX.Y.Z-prerelease supplies its version;
# a branch uses the development prerelease version set in the projects. Run from the repository root.
set -euo pipefail
export LC_ALL=C

branch_version() {
  local project project_version version=""
  for project in StudioWhy.Terraform.Plugin StudioWhy.Terraform.Plugin.Annotations StudioWhy.Terraform.Plugin.Testing; do
    project_version=$(dotnet msbuild "$project/$project.csproj" -nologo -getProperty:Version | tr -d '\r')
    if [ -z "$project_version" ]; then
      echo "::error::$project/$project.csproj has an empty <Version>." >&2
      return 1
    fi
    if [ -n "$version" ] && [ "$project_version" != "$version" ]; then
      echo "::error::$project/$project.csproj has <Version> $project_version, but another packable project has $version." >&2
      return 1
    fi
    version=$project_version
  done
  printf '%s\n' "$version"
}

release_ref=${RELEASE_REF:-${GITHUB_REF:?}}

case "$release_ref" in
  refs/tags/*)
    tag=${release_ref#refs/tags/}
    number='(0|[1-9][0-9]*)'
    identifier='(0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)'
    pattern="^v${number}\.${number}\.${number}(-${identifier}(\.${identifier})*)?$"
    if [[ ! "$tag" =~ $pattern ]]; then
      echo "::error::Invalid release tag '$tag'. Expected vX.Y.Z or vX.Y.Z-prerelease, for example v0.2.0 or v0.2.0-beta.1." >&2
      exit 1
    fi
    printf '%s\n' "${tag#v}"
    ;;
  refs/heads/*)
    branch_version
    ;;
  *)
    echo "::error::Cannot determine a package version from '$release_ref'." >&2
    exit 1
    ;;
esac
