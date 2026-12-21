# Decisions

## Confirmed decisions

### 2026-12-21: Task decomposition format

**Decision:** Use one Markdown file per task in `requirements/tasks/`, named
`IAA-{xxx}.md`, plus `INDEX.md`.

**Rationale:** A consistent identifier and one-file-per-task format makes tasks
easy to assign, link, filter, and implement without ambiguity.

**Consequences:** The backlog contains approximately 34 focused tasks rather
than a small set of large epics.

### 2026-12-21: Task language

**Decision:** All task names, descriptions, scope, and acceptance criteria will
be in English.

**Rationale:** English is the repository's technical language under NFR-8.

**Consequences:** User-facing Polish wording remains in future application
implementations and is outside this decomposition task.

### 2026-12-21: Dependency approach

**Decision:** Record dependencies as direct implementation prerequisites.

**Rationale:** Direct dependencies help the team establish a usable build
sequence without implying that every later task must depend on every earlier
task.

**Consequences:** Some tasks may start in parallel when their dependencies are
independent.

## Open questions

- Product-owner decision for the default paid market-data provider priority.
- Verified OKI calculation and asset-class rules.
- Verified IKE withdrawal and IKZE withdrawal tax conditions.
