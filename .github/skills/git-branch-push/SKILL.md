---
name: git-branch-push
description: Prepare and push task changes on an approved feature/IAA branch without ever pushing to master.
---

# Git branch and push workflow

Use this skill when the developer explicitly asks to prepare, commit, or push
changes. Invoking the skill or implementing a task does not by itself authorize
a commit or push.

## Branch naming

Use only task branches matching:

```text
feature/IAA-xxx_<keyword>
```

- Replace `IAA-xxx` with the exact three-digit task identifier, such as
  `IAA-014`.
- Choose a descriptive lowercase keyword using letters, digits, or hyphens.
- The keyword after `_` must be 1–15 characters.
- Example: `feature/IAA-014_market-data`.
- If the task has no identifiable IAA task ID, ask the developer rather than
  inventing one.
- Check that the branch name is available and that any existing branch with
  that name belongs to this task before using it.

## Before committing or pushing

1. Inspect the current branch, worktree status, and diff. Preserve unrelated or
   user-authored changes.
2. Ensure the work is on a correctly named task branch. Do not push commits
   made on `master` or another nonconforming branch. If changing branches could
   endanger uncommitted work, stop and ask before proceeding.
3. Use the explicit task reference or conforming branch to identify the IAA
   issue, and ensure it is moved to `In Progress` (`W toku`) as soon as work
   begins—including specification, investigation, and planning. Do not wait
   for implementation or branch preparation.
4. Run the smallest relevant validation and review the exact staged diff.
5. Stage and commit only changes belonging to this task. Follow repository
   commit-message conventions, including required trailers.

## Jira status synchronization

After a commit is created successfully, move the matching Jira issue to
`In Review` (`W trakcie weryfikacji`). Keep it in `In Review` while the commit
is awaiting review, and do not move it to Done automatically.

- A failed commit does not trigger the In Review transition.
- A task with no identifiable IAA task ID must not be associated with a Jira
  issue.
- If Jira access or the expected transition is unavailable, stop status
  synchronization and report the blocker explicitly.

## Push safety

- **Never push anything to `master`.** This prohibits direct pushes and any
  refspec, alias, or push option that would update `master`.
- Push only the exact conforming feature branch for this task.
- Before pushing, verify the remote and destination ref. Do not use `--all`,
  `--mirror`, wildcard refspecs, or force-push options.
- Do not rewrite published history or force-push unless the developer
  explicitly authorizes that specific action.
- If the destination cannot be verified or the available Git/GitHub capability
  is unavailable, stop and report the blocker; do not imply that the push
  succeeded.

After a successful push, report the branch name, commit(s), validation run,
and remote destination.
