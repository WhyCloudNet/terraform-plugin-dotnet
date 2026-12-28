# Agent instructions

This repository is the WhyCloud Terraform plugin host (`TERA/terraform-plugin`). It is the fork to change. `TerraformPluginDotNet` in the meta-repo is a reference copy. Do not patch this tree by editing that copy instead.

The binding specs live in the WhyCloud meta-repo at `docs/bot-specs/`. If this checkout is inside that meta-repo, read `../../AGENTS.md` and those specs before editing.

## Stop rules

Do not merge. Do not push to the default branch. Branch name: `bot/<issue-number>-<slug>`. One open bot branch in this repository.

Follow this repo's `Directory.Build.props` and `.editorconfig`. StyleCop is on. Warnings are errors. Do not disable a rule to make a change compile.

Follow the C# style guide in [STYLEGUIDE.md](STYLEGUIDE.md).

Do not change `TargetFramework` unless the issue says to.

Do not commit secrets. Plugin tests that need a Terraform binary are container or unit tests, not an excuse to apply a plan to a long-lived host.

A change here is merged here first. The meta-repo pointer moves in a separate pull request.
