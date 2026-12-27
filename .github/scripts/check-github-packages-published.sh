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

run_info=$(gh api "repos/$repo/actions/runs/$run_id" --jq '[.head_branch, .head_sha] | @tsv')
read -r tag head_sha <<< "$run_info"

# Resolve the tag ref itself, so a branch or commit SHA with the same name is not accepted as a tag.
# A missing tag ref fails the lookup and stops the script.
if ! tag_object=$(gh api "repos/$repo/git/ref/tags/$tag" --jq '[.object.type, .object.sha] | @tsv'); then
  echo "::error::Release run $run_id published to GitHub Packages, but '$tag' is not a tag."
  exit 1
fi
read -r object_type tag_commit <<< "$tag_object"
if [ "$object_type" = "tag" ]; then
  tag_commit=$(gh api "repos/$repo/git/tags/$tag_commit" --jq '.object.sha')
fi
if [ "$tag_commit" != "$head_sha" ]; then
  echo "::error::Release run $run_id published to GitHub Packages, but tag '$tag' does not point at $head_sha."
  exit 1
fi

version=$(RELEASE_REF="refs/tags/$tag" bash .github/scripts/get-release-version.sh)
{
  echo "publish=true"
  echo "tag=$tag"
  echo "version=$version"
} >> "$GITHUB_OUTPUT"
echo "Release run $run_id published $tag ($version) to GitHub Packages. Publishing to NuGet.org."
