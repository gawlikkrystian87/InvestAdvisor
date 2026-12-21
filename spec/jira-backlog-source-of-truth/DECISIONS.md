# Decisions

## Confirmed decisions

### 2026-12-21: Make Jira canonical for implementation tasks

**Decision:** Use Jira project IAA as the sole canonical implementation
backlog, and remove `requirements/tasks/`, including its index and all task
files.

**Rationale:** The 60 tasks have been migrated to Jira, so maintaining the same
task set in the repository would create duplicate sources of truth.

**Consequences:** Contributors need Jira access to view task descriptions and
dependencies. Source IDs remain discoverable through issue summaries and
`source-iaa-xxx` labels.

### 2026-12-21: Update related specifications and references

**Decision:** Update the task-decomposition specification and the tagged
IAA-001 architecture specification to direct contributors to Jira. Update
other repository instructions only if they still refer to the removed task
directory as the active backlog.

**Rationale:** The specifications should describe the actual task workflow and
avoid stale references.

**Consequences:** Copilot skills that do not reference the task directory remain
unchanged.

### 2026-12-21: Include the requirements document deletion

**Decision:** Include the currently deleted `requirements/REQUIREMENTS.md` in
the requested commit along with the task-directory removal.

**Rationale:** The developer explicitly approved committing every current
worktree change, including this deletion.

**Consequences:** The repository no longer contains that requirements
document; the Jira backlog is the remaining tracked task source.

## Open questions

- None.
