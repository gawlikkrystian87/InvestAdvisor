# Jira Status Synchronization Decisions

## 2026-12-21: Synchronize Jira with task lifecycle

**Decision:** When any work starts on an IAA task—including specification,
investigation, planning, or implementation—move its Jira issue to `In Progress`.
After a successful commit for the task, move the issue to `In Review`. Do not
move it to Done automatically.

**Alternatives considered:**

- Keep Jira status entirely manual.
- Move Jira to Done immediately after commit.

Manual status updates leave the board out of sync. Moving to Done after commit
skips review and is inconsistent with the requested commit-to-review rule.

**Rationale:** Task work and commit state are observable lifecycle events, and
the Jira board should reflect them while preserving a separate review decision.

**Consequences:** Repository instructions and commit/spec workflows must derive
the Jira issue from the IAA task identifier, attempt the In Progress transition
as soon as task work begins, transition to In Review after a successful commit,
and report Jira failures explicitly.

## Open questions

- None.
