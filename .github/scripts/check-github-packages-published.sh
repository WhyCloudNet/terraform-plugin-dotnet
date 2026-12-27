#!/bin/bash
# Decides whether the completed release workflow run $RUN_ID published its packages to GitHub Packages.
# That job succeeds only for a v* tag, so a successful job means the run released that tag.
# Writes publish=true or publish=false to $GITHUB_OUTPUT, and when publishing, tag=<tag> and version=<version>.
# Uses GH_TOKEN. Run from the repository root.
set -euo pipefail

repo=${GITHUB_REPOSITORY:?}
run_id=${RUN_ID:?}
publish_job="Publish NuGet packages to GitHub Packages"

skip() {
  echo "$1 NuGet.org publishing is skipped."
  echo "publish=false" >> "$GITHUB_OUTPUT"
  exit 0
}

conclusion=$(gh api --paginate "repos/$repo/actions/runs/$run_id/jobs" \
  --jq ".jobs[] | select(.name == \"$publish_job\") | .conclusion")
if [ "$(grep -c . <<< "$conclusion" || true)" -gt 1 ]; then
  echo "::error::Found more than one '$publish_job' job in release run $run_id"
  exit 1
fi
if [ "$conclusion" != "success" ]; then
  skip "The '$publish_job' job in release run $run_id concluded '${conclusion:-missing}'."
fi

tag=$(gh api "repos/$repo/actions/runs/$run_id" --jq '.head_branch')
head_sha=$(gh api "repos/$repo/actions/runs/$run_id" --jq '.head_sha')
tag_commit=$(gh api "repos/$repo/commits/$tag" --jq '.sha' 2>/dev/null || true)
if [ "$tag_commit" != "$head_sha" ]; then
  echo "::error::Release run $run_id published to GitHub Packages, but '$tag' is not a tag at $head_sha."
  exit 1
fi

version=$(GITHUB_REF="refs/tags/$tag" bash .github/scripts/get-release-version.sh)
{
  echo "publish=true"
  echo "tag=$tag"
  echo "version=$version"
} >> "$GITHUB_OUTPUT"
echo "Release run $run_id published $tag ($version) to GitHub Packages. Publishing to NuGet.org."
