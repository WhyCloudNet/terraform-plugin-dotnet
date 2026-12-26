#!/bin/bash
# Publishes .nupkg files in ./packages to GitHub Packages for WhyCloudNet.
# Skips .snupkg symbol packages because GitHub Packages does not support them.
set -euo pipefail

source_url="https://nuget.pkg.github.com/WhyCloudNet/index.json"
token=${NUGET_AUTH_TOKEN:?}

shopt -s nullglob
packages=(packages/*.nupkg)
if [ "${#packages[@]}" -eq 0 ]; then
  echo "::error::No .nupkg files found in ./packages"
  exit 1
fi

for package in "${packages[@]}"; do
  dotnet nuget push "$package" \
    --source "$source_url" \
    --api-key "$token" \
    --no-symbols \
    --skip-duplicate
done
