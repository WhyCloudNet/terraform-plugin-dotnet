#!/bin/bash
# Creates the GitHub release for $GITHUB_REF_NAME when it does not exist, then attaches the
# .nupkg and .snupkg files in ./packages. Uses GH_TOKEN. Does not publish to a package registry.
set -euo pipefail

tag=${GITHUB_REF_NAME:?}
repo=${GITHUB_REPOSITORY:?}
shopt -s nullglob
packages=(packages/*.nupkg packages/*.snupkg)
if [ "${#packages[@]}" -eq 0 ]; then
  echo "::error::No packages found in ./packages"
  exit 1
fi

if view_error=$(gh release view "$tag" --repo "$repo" 2>&1 >/dev/null); then
  gh release upload "$tag" "${packages[@]}" --repo "$repo" --clobber
elif [ "$view_error" = "release not found" ]; then
  create_args=(release create "$tag" "${packages[@]}" --repo "$repo" --verify-tag --title "$tag")
  if [[ "$tag" == *-* ]]; then
    create_args+=(--prerelease)
  fi
  gh "${create_args[@]}"
else
  printf '%s\n' "$view_error" >&2
  exit 1
fi
