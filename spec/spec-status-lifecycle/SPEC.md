# Specification Status Lifecycle

## Status
IMPLEMENTED

## Context/problem

Moving implementation tracking to Jira left repository task specifications
without a distinct, consistent status lifecycle. Jira status and specification
status describe different things and must not be conflated.

## Intended outcome

Keep the state and readiness of each task specification visible in its
`SPEC.md`, independently of the corresponding Jira issue status.

## Scope

- Define the valid specification statuses and their meanings.
- Update status values in existing task `SPEC.md` files to the agreed
  vocabulary, preserving completed status and marking specification-ready
  tasks accurately.
- Update the specification workflow guidance to use and maintain this
  lifecycle.

## Non-goals

- Change Jira statuses or Jira workflow behavior.
- Change task scope, implementation decisions, or acceptance criteria beyond
  correcting the specification status value.
- Change application code.

## Agreed behavior and approach

Each task `SPEC.md` has a `## Status` section immediately after its title. Put
the status on the next line, using one of these exact uppercase values:

- `NEW`: the task has been recorded, but specification work has not started.
- `IN PROGRESS`: the task scope or approach is being clarified or documented.
- `READY FOR IMPLEMENTATION`: scope, approach, and acceptance criteria are
  agreed and clear enough to implement.
- `IMPLEMENTED`: the requested implementation is complete and verified.

Specification status describes the specification's lifecycle, not the
implementation's current Jira workflow state. A spec remains `READY FOR
IMPLEMENTATION` while implementation work is underway; change it to
`IMPLEMENTED` only after implementation and applicable verification are
complete.

Keep existing `IMPLEMENTED` statuses unchanged. Replace the former `spec done`
value with `READY FOR IMPLEMENTATION` where the documented specification
criteria are met. Do not infer or change a Jira status from a specification
status.

## Acceptance criteria

- Every existing task `SPEC.md` has one `## Status` section immediately after
  its title, with exactly one of the four uppercase valid statuses on the next
  line.
- No task `SPEC.md` uses `spec done` or `implementation in progress` as a
  status value.
- Workflow guidance defines all four states consistently with this
  specification, including that `IN PROGRESS` is for specification work and
  `READY FOR IMPLEMENTATION` remains in effect during coding.
- Workflow guidance states that specification status and Jira status are
  independent.
- IAA-001 remains `IMPLEMENTED`.
- Jira issue fields and workflow states are not changed as part of applying
  this specification.

## Constraints, dependencies, and risks

- Repository status values must remain consistent across task specifications
  and specification workflow guidance.
- Existing completed specifications must not be downgraded.
- Jira access is independent of the ability to record specification status.

## Open questions

- None.

## Implementation and verification notes

- Implementation status: complete.
- Verification: all seven task `SPEC.md` files have one `## Status` section
  immediately after the title and one allowed uppercase status on the following
  line; `git diff --check` passed.
