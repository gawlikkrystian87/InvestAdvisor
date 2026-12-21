# Requirements Task Decomposition

Title and status: Requirements backlog decomposition, `spec done`

## Context

The repository contains a Polish product requirements document in
`requirements/REQUIREMENTS.md`. It defines an investment portfolio, tax,
market-data, AI, education, PWA, security, deployment, and open-source scope.
The developer requested that this scope be converted into small, implementation-
ready English tasks.

## Intended outcome

Create a dependency-ordered backlog under `requirements/tasks/`. Each task must
be independently understandable, sufficiently small to implement in a focused
change, and traceable to the source requirement IDs.

## Scope

- Establish architecture and repository groundwork tasks.
- Split each major functional area into focused tasks.
- Record dependencies between tasks.
- Preserve the milestone order from the source requirements.
- Write task descriptions and acceptance criteria in English.

## Non-goals

- Implement application code or infrastructure.
- Resolve open product decisions already marked for later verification.
- Change `requirements/REQUIREMENTS.md`.
- Select unresolved third-party providers or OKI legal details without evidence.

## Agreed approach

Use identifiers `IAA-001` through `IAA-034`. Create one Markdown file per task
and an index file with task names and dependencies. Use the source requirement
IDs as traceability labels.

Tasks follow these rules:

1. Start with architecture, repository structure, domain contracts, and shared
   configuration.
2. Implement deterministic calculations and data foundations before dependent
   AI features.
3. Keep provider, broker, and LLM integrations behind interfaces.
4. Use explicit dependencies only for actual implementation prerequisites.
5. Include measurable acceptance criteria and relevant edge cases.

## Acceptance criteria

- `requirements/tasks/` exists.
- Every task file is written in English.
- Task identifiers are unique and use the `IAA-{xxx}` format.
- The index is present and lists dependencies.
- The backlog covers the source requirements, including open/open-to-verify items
  as preparatory or verification tasks.
- No application source code is modified.

## Constraints and dependencies

- Technical stack decisions remain open and belong to IAA-001.
- Polish legal and tax details require verification before implementation.
- Existing market-data plugin code may be reused or replaced.
- P-1 through P-6 from the source requirements are global constraints.

## Open questions

- Default priority of paid market-data providers remains with the product owner.
- OKI legislative details remain to be verified.
- IKE withdrawal and IKZE tax conditions require legal verification.

## Implementation and verification notes

- Implementation status: complete for specification deliverable.
- Verification: 60 task files and `INDEX.md` were generated.
- Dependency check: all `IAA-*` dependencies reference existing task files.
