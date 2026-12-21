# Jira Backlog as Source of Truth

Title and status: Jira backlog source of truth, `spec done`

## Context/problem

The 60 implementation tasks from `requirements/tasks/` have been migrated to
Jira project IAA. Keeping the same task set checked into the repository creates
two competing sources of truth. The requirements-task-decomposition
specification and the IAA-001 architecture specification should describe the
Jira-based workflow instead.

## Intended outcome

Use Jira project IAA as the canonical location for implementation tasks while
retaining the source IDs (`IAA-001` through `IAA-060`) on their Jira issues.

## Scope

- Remove the entire `requirements/tasks/` directory, including its index and
  task Markdown files.
- Remove `requirements/REQUIREMENTS.md`.
- Update `spec/requirements-task-decomposition/SPEC.md` and its decisions to
  document that the 60-task backlog is maintained in Jira.
- Update `spec/IAA-001/SPEC.md` to identify Jira project IAA as the source of
  implementation tasks.
- Update any remaining repository instructions that directly refer to
  `requirements/tasks/` as the active task source.

## Non-goals

- Do not create, delete, or otherwise modify Jira issues as part of this
  repository cleanup.
- Do not modify Copilot skills that have no references to the retired task
  directory.

## Agreed behavior and approach

- Jira project IAA is the canonical implementation backlog.
- Locate migrated tasks by the `requirements-task` label; each issue also has
  its corresponding `source-iaa-xxx` label and source ID in its summary.
- Remove the repository copies rather than retaining a generated snapshot.
- Keep the IAA-001 architecture specification, but update it to refer
  contributors to Jira for implementation task tracking.
- Update the task-decomposition specification and decision record so they no
  longer promise task files under `requirements/tasks/`.

## Acceptance criteria

- `requirements/tasks/` and its files are removed.
- `requirements/REQUIREMENTS.md` is removed.
- The task-decomposition specification and decisions identify Jira project IAA
  as the canonical backlog and record the completed migration.
- The IAA-001 architecture specification refers contributors to Jira for the
  implementation backlog.
- No active repository guidance or skill directs contributors to use the
  removed task files.
- The 60 Jira issues remain unchanged by the cleanup.

## Constraints, dependencies, and risks

- The Jira project is `IAA`; source IDs are distinct from Jira's generated
  issue keys.
- Jira access is required to browse and update the backlog.
- Removing the local task files means task details are available through Jira,
  not offline in the repository.

## Open questions

- None.

## Implementation and verification notes

- Implementation status: not started.
- Verification: pending implementation.
