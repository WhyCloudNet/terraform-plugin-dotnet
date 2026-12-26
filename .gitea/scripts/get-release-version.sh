#!/bin/bash
# Prints the package version for the ref in $GITHUB_REF. A tag vX.Y.Z or vX.Y.Z-prerelease supplies its version;
# a branch uses the development prerelease version set in the projects. Run from the repository root.
set -euo pipefail
export LC_ALL=C

case "${GITHUB_REF:?}" in
  refs/tags/*)
    tag=${GITHUB_REF#refs/tags/}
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
    dotnet msbuild StudioWhy.Terraform.Plugin/StudioWhy.Terraform.Plugin.csproj -nologo -getProperty:Version
    ;;
  *)
    echo "::error::Cannot determine a package version from '$GITHUB_REF'." >&2
    exit 1
    ;;
esac
