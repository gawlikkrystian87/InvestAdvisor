# Jira Status Synchronization

Title and status: Jira status synchronization, `implemented`

## Context/problem

Jira project IAA is the canonical implementation backlog, but repository
workflow instructions did not require Jira status changes as work progressed.
This allowed implementation and commit state to diverge from the Jira board.

## Intended outcome

Keep the Jira issue for an IAA task aligned with task work and commit events:

- any work start (including specification, investigation, or planning) moves
  the issue to In Progress;
- successful commit moves the issue to In Review;
- Done remains a separate review/merge decision.

## Scope

- Add Jira status synchronization to repository-level Copilot instructions.
- Add the lifecycle rules to the Git/commit and specification workflows.
- Transition to In Progress at the start of any work on an identified IAA task,
  not only at implementation start.
- Define failure behavior when Jira access or a transition is unavailable.

## Non-goals

- Do not automatically move issues to Done.
- Do not infer IAA task identifiers outside task branches or explicit Jira
  task references.
- Do not alter Jira issue descriptions or fields.

## Agreed behavior and approach

The IAA task identifier must come from a conforming task branch or an explicit
task reference. As soon as any work starts on that task—including specification,
investigation, or planning—transition the matching Jira issue to `In Progress`
(`W toku`). Do not wait for implementation.

After a commit for that task is created successfully, transition the matching
Jira issue to `In Review` (`W trakcie weryfikacji`). If the commit fails, do
not move the issue to In Review.

Jira synchronization is mandatory when the issue and transition are available.
If Jira access or the expected transition is unavailable, report the blocker
without claiming that the status changed.

## Acceptance criteria

- Repository instructions explicitly require In Progress when any work starts,
  including specification, investigation, and planning.
- Commit workflow instructions explicitly require In Review after a successful
  commit.
- Instructions do not require or imply automatic movement to Done.
- Blocking Jira availability or transition errors are reported explicitly.
- Each IAA task branch remains the source for the matching Jira issue key.

## Constraints, dependencies, and risks

- Jira project IAA and Jira transition names are external workflow
  dependencies.
- Workflow automation cannot succeed when Jira access or permissions are
  unavailable.
- Transitions should use the Jira status/transition available on the issue;
  localized status names must not be invented or hard-coded as canonical
  identifiers.

## Open questions

- None.

## Implementation and verification notes

- Implementation status: complete for repository workflow documentation.
- Verification: repository instructions and workflow skills were inspected and
  updated consistently.
