#!/bin/bash
# Checks that each .nupkg in $PACKAGE_DIR contains its PDB next to the DLL, at lib/<framework>/<id>.pdb,
# so Source Link, deterministic source paths, and compiler flags can be read from the .nupkg alone.
# PACKAGE_IDS lists the plugin, annotations and testing package ids. Run from the repository root.
set -euo pipefail
read -r -a package_ids <<< "${PACKAGE_IDS:?}"
framework=$(dotnet msbuild StudioWhy.Terraform.Plugin/StudioWhy.Terraform.Plugin.csproj -nologo -getProperty:TargetFramework | tr -d '\r')

status=0
for id in "${package_ids[@]}"; do
  escaped_id=${id//./\\.}
  nupkg=$(find "$PACKAGE_DIR" -maxdepth 1 -regextype posix-extended -regex ".*/$escaped_id\.[0-9]+\.[^/]*\.nupkg")
  if [ "$(echo "$nupkg" | grep -c .)" -ne 1 ]; then
    echo "::error::Expected one $id .nupkg in $PACKAGE_DIR, found: $nupkg"
    status=1
    continue
  fi
  pdb="lib/$framework/$id.pdb"
  entries=$(unzip -Z1 "$nupkg")
  if grep -Fxq "$pdb" <<< "$entries"; then
    echo "$(basename "$nupkg") contains $pdb"
  else
    echo "::error::$(basename "$nupkg") does not contain $pdb"
    status=1
  fi
done
exit "$status"
