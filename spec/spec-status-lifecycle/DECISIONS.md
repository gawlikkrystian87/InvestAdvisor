# Decisions

## Confirmed decisions

### 2026-12-21: Keep specification status in each task spec

**Decision:** Record the specification lifecycle in each task's `SPEC.md` and
establish the convention for all task specs and specification workflow
guidance.

**Rationale:** Jira status tracks Jira workflow, while the repository needs to
show whether a task's specification is new, being prepared, ready, or
implemented.

**Consequences:** Task specs and workflow guidance use a separate, consistent
status vocabulary. Jira status is not inferred from or changed by a spec
status.

### 2026-12-21: Use four specification status values

**Decision:** Use exactly `NEW`, `IN PROGRESS`, `READY FOR IMPLEMENTATION`, and
`IMPLEMENTED`. Normalize the requested spelling `redy` to `ready`.

**Rationale:** The four values distinguish unstarted work, specification
preparation, implementation readiness, and verified completion.

**Consequences:** Existing `spec done` values become `READY FOR IMPLEMENTATION`.
Existing `implemented` values remain `IMPLEMENTED`.

### 2026-12-21: Keep status meanings specific to specification lifecycle

**Decision:** `IN PROGRESS` applies only while clarifying or documenting the
specification. Keep the spec at `READY FOR IMPLEMENTATION` while coding; set
`IMPLEMENTED` only after requested implementation and applicable verification
are complete.

**Rationale:** This preserves a clear distinction between specification
readiness and Jira's implementation workflow.

**Consequences:** The spec status does not mirror Jira's In Progress or In
Review states.

### 2026-12-21: Preserve IAA-001 completion status

**Decision:** Keep `spec/IAA-001/SPEC.md` at `IMPLEMENTED`.

**Rationale:** Its architecture documentation is already recorded as complete;
the new lifecycle convention does not reopen that work.

**Consequences:** Applying the status convention must not downgrade IAA-001.

### 2026-12-21: Put status in a dedicated uppercase section

**Decision:** Put specification status in a `## Status` section immediately
after each `SPEC.md` title. Write one uppercase status value on the following
line.

**Rationale:** A dedicated, visually prominent section makes specification
state easy to find and avoids combining it with the title.

**Consequences:** Every task spec and the workflow guidance use the same
heading, placement, and uppercase values.

## Open questions

- None.
