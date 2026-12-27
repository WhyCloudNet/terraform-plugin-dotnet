#!/bin/bash
# Publishes the expected .nupkg files in ./packages (or $PACKAGE_DIR) to GitHub Packages for the
# repository owner ($GITHUB_REPOSITORY_OWNER, set by GitHub Actions).
# Skips .snupkg symbol packages because GitHub Packages does not support them.
set -euo pipefail

source_url="https://nuget.pkg.github.com/${GITHUB_REPOSITORY_OWNER:?}/index.json"
token=${NUGET_AUTH_TOKEN:?}
package_dir=${PACKAGE_DIR:-packages}
read -r -a expected_ids <<< "${PACKAGE_IDS:?}"

if [ "${#expected_ids[@]}" -eq 0 ]; then
  echo "::error::PACKAGE_IDS must not be empty"
  exit 1
fi

shopt -s nullglob
all_nupkgs=("$package_dir"/*.nupkg)
if [ "${#all_nupkgs[@]}" -ne "${#expected_ids[@]}" ]; then
  echo "::error::Expected ${#expected_ids[@]} .nupkg files in $package_dir, found ${#all_nupkgs[@]}: ${all_nupkgs[*]}"
  exit 1
fi

to_push=()
for id in "${expected_ids[@]}"; do
  escaped_id=${id//./\\.}
  nupkg=$(find "$package_dir" -maxdepth 1 -regextype posix-extended -regex ".*/$escaped_id\.[0-9]+\.[^/]*\.nupkg")
  if [ "$(echo "$nupkg" | grep -c .)" -ne 1 ]; then
    echo "::error::Expected one $id .nupkg in $package_dir, found: $nupkg"
    exit 1
  fi
  to_push+=("$nupkg")
done

for package in "${to_push[@]}"; do
  dotnet nuget push "$package" \
    --source "$source_url" \
    --api-key "$token" \
    --no-symbols \
    --skip-duplicate
done
