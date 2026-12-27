#!/bin/bash
# Checks that the packed packages in $PACKAGE_DIR exactly match the version for the ref in $RELEASE_REF,
# or in $GITHUB_REF when $RELEASE_REF is not set.
# Writes version=<version> to $GITHUB_OUTPUT. Run from the repository root.
set -euo pipefail
read -r plugin_id annotations_id testing_id <<< "${PACKAGE_IDS:?}"
script_dir=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
release_ref=${RELEASE_REF:-${GITHUB_REF:?}}
expected=$(bash "$script_dir/get-release-version.sh")

for id in "$plugin_id" "$annotations_id" "$testing_id"; do
  nupkg=$(find "$PACKAGE_DIR" -maxdepth 1 -regextype posix-extended -regex ".*/$id\.[0-9]+\.[^/]*\.nupkg")
  if [ "$(echo "$nupkg" | grep -c .)" -ne 1 ]; then
    echo "::error::Expected one $id .nupkg, found: $nupkg"
    exit 1
  fi
  version=$(basename "$nupkg" .nupkg)
  version=${version#"$id."}
  if [ "$version" != "$expected" ]; then
    echo "::error::$id is version $version, expected $expected for $release_ref"
    exit 1
  fi
  if [ ! -f "$PACKAGE_DIR/$id.$version.snupkg" ]; then
    echo "::error::$id.$version.snupkg is missing"
    exit 1
  fi
  for package in "$nupkg" "$PACKAGE_DIR/$id.$version.snupkg"; do
    metadata=$(python3 "$script_dir/nuspec-version.py" "$package")
    if [ "$metadata" != "$expected" ]; then
      echo "::error::$package contains version '$metadata', expected $expected for $release_ref"
      exit 1
    fi
  done
  echo "$id $version (.nupkg and .snupkg)"
done

echo "version=$expected" >> "$GITHUB_OUTPUT"
echo "All three packages are version $expected"
