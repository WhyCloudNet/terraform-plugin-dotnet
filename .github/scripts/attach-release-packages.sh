#!/bin/bash
# Creates the GitHub release for $GITHUB_REF_NAME when it does not exist, then attaches the
# .nupkg and .snupkg files in ./packages. Uses GH_TOKEN. Does not publish to a package registry.
set -euo pipefail

tag=${GITHUB_REF_NAME:?}
shopt -s nullglob
packages=(packages/*.nupkg packages/*.snupkg)
if [ "${#packages[@]}" -eq 0 ]; then
  echo "::error::No packages found in ./packages"
  exit 1
fi

if gh release view "$tag" --repo "$GITHUB_REPOSITORY" >/dev/null 2>&1; then
  gh release upload "$tag" "${packages[@]}" --repo "$GITHUB_REPOSITORY" --clobber
else
  create_args=(release create "$tag" "${packages[@]}" --repo "$GITHUB_REPOSITORY" --verify-tag --title "$tag")
  if [[ "$tag" == *-* ]]; then
    create_args+=(--prerelease)
  fi
  gh "${create_args[@]}"
fi
