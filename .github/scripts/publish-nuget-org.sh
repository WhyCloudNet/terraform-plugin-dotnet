#!/bin/bash
# Publishes the expected .nupkg files in ./packages (or $PACKAGE_DIR), with their .snupkg symbol
# packages, to NuGet.org. NUGET_API_KEY is a short-lived key from trusted publishing.
set -euo pipefail

source_url="https://api.nuget.org/v3/index.json"
package_dir=${PACKAGE_DIR:-packages}
: "${NUGET_API_KEY:?}"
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

all_snupkgs=("$package_dir"/*.snupkg)
if [ "${#all_snupkgs[@]}" -ne "${#expected_ids[@]}" ]; then
  echo "::error::Expected ${#expected_ids[@]} .snupkg files in $package_dir, found ${#all_snupkgs[@]}: ${all_snupkgs[*]}"
  exit 1
fi

find_one() {
  local id=$1 extension=$2
  local escaped_id=${id//./\\.}
  local matches
  matches=$(find "$package_dir" -maxdepth 1 -regextype posix-extended -regex ".*/$escaped_id\\.[0-9]+\\.[^/]*\\.$extension")
  if [ "$(grep -c . <<< "$matches" || true)" -ne 1 ]; then
    echo "::error::Expected one $id .$extension in $package_dir, found: $matches" >&2
    return 1
  fi
  printf '%s\n' "$matches"
}

to_push=()
for id in "${expected_ids[@]}"; do
  nupkg=$(find_one "$id" nupkg)
  snupkg=$(find_one "$id" snupkg)
  if [ "$(basename "$nupkg" .nupkg)" != "$(basename "$snupkg" .snupkg)" ]; then
    echo "::error::$(basename "$snupkg") does not match $(basename "$nupkg")"
    exit 1
  fi
  to_push+=("$nupkg")
done

for package in "${to_push[@]}"; do
  dotnet nuget push "$package" \
    --source "$source_url" \
    --skip-duplicate
done
