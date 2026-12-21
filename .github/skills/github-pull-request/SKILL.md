---
name: github-pull-request
description: Prepare and create a focused pull request from a compliant feature/IAA branch, with inline explanations for non-obvious changed code.
---

# GitHub pull request workflow

Use this skill when the developer explicitly asks to open or update a pull
request. Do not create or modify a PR merely because this skill is available.

## Preflight

1. Read the task scope and inspect the complete branch diff against the chosen
   base branch.
2. Confirm the source branch matches
   `feature/IAA-xxx_<keyword>`: exact task ID and a 1–15-character lowercase
   keyword suffix.
3. Confirm changes are task-scoped, relevant validation has been run, and the
   branch has been pushed successfully.
4. Select the requested base branch, or the repository's configured default
   when the developer did not specify one. A PR may target `master`; this does
   not authorize pushing commits directly to `master`.
5. If the branch, diff, validation, or destination is unclear, stop and ask
   rather than opening a misleading PR.

## Inline comments

- Add inline PR comments to selected changed lines when they contain behavior
  that is genuinely non-obvious and a brief explanation will help reviewers.
- Prioritize subtle invariants, compatibility constraints, security boundaries,
  and non-obvious edge-case handling.
- Keep each comment concise and explanatory. Do not use inline comments for
  routine code, nitpicks, generic praise, or information already clear from the
  code or PR description.
- Do not manufacture comments to meet a quota. If the diff has no parts that
  need explanation, add none and say so in the completion summary.
- Never include secrets, personal financial data, or unrelated private
  information in PR comments.

## Create or update the PR

- Write a concise title and description covering the task, behavior changed,
  validation performed, and any known limitations.
- Use GitHub MCP tools for repository operations when available. Search for the
  exact tool before invoking a deferred tool; do not guess tool names or
  parameters.
- Verify the resulting PR's source branch and base branch. Never push directly
  to `master`; a PR targeting `master` is allowed.
- Report the PR URL, source and base branches, validation, and any inline
  comments added. If no suitable GitHub capability or permission is available,
  report that explicitly.
