---
name: spec-first-workflow
description: Clarify a requested change with the developer, record an agreed specification and decisions under spec/, and wait for an explicit implementation request before changing application code.
---

# Specification-first workflow

Use this workflow for a new feature, a behavior change, or a request to define work before implementation. The specification phase is a conversation and documentation task, not a coding task.

## 1. Understand and clarify

Before creating files:

- Inspect relevant repository documentation and existing implementation when available. Treat `requirements/REQUIREMENTS.md` as product context, not as permission to implement unrelated requirements.
- Establish the problem, intended users, desired outcome, current behavior, scope, and explicit non-goals.
- Clarify observable behavior, acceptance criteria, constraints, dependencies, compatibility, data/privacy implications, and important failure or edge cases.
- For decisions that belong to the developer, explain viable options and recommend one with a concise rationale. Ask the developer to decide rather than silently choosing.
- Ask focused questions until there is enough agreement to describe a complete, testable approach. Group related questions; do not ask questions already answered by the repository or conversation.
- Keep assumptions distinct from confirmed decisions. If a necessary answer is unavailable, leave the item open and keep the specification status as `new`.

Do not modify application code, tests, build configuration, or unrelated documentation during this phase. Do not create the task folder until the task can be named and the initial scope and approach are clear.

## 2. Record the specification

After the developer and AI have established the approach, create `spec/<task-slug>/` using a short, descriptive kebab-case name. Include:

- `SPEC.md` — the agreed problem, behavior, scope, constraints, and criteria.
- `DECISIONS.md` — developer decisions, rationale, and relevant consequences.

Use English for technical specification files. Keep them focused on this task.

`SPEC.md` should contain:

1. Title and status: `new`, `spec done`, `implementation in progress`, or `implemented`.
2. Context/problem and intended outcome.
3. Scope and non-goals.
4. Agreed behavior and approach, including relevant interfaces or data-flow details.
5. Acceptance criteria written so they can be verified.
6. Constraints, dependencies, edge cases, and risks.
7. Open questions, if any.
8. Implementation and verification notes, initially marked not started.

`DECISIONS.md` should list each material developer decision with its date (when known), the decision, rationale, and consequences. Include alternatives considered when they help explain the choice. Record unresolved items as open questions, not decisions. Do not invent dates, decisions, or rationale.

Set status to `spec done` only when the developer has agreed to a sufficiently clear scope and approach, acceptance criteria are testable, and there are no unresolved implementation-blocking questions. Otherwise use `new` and make remaining questions explicit. A specification may be refined later; preserve the decision history and update the status and documents accordingly.

## 3. Stop after specification

Once the specification is recorded, summarize its location and current status. Make no application-code changes and do not begin implementation unless the developer explicitly requests implementation based on that specification. Requests to discuss, inspect, or revise the specification alone do not authorize coding.

## 4. Implement only on explicit request

When implementation is explicitly requested:

- Read the task's `SPEC.md` and `DECISIONS.md` first. Confirm any conflicts with the developer before proceeding; do not silently change agreed behavior.
- Set status to `implementation in progress` while work is underway.
- Follow repository instructions and existing code patterns. Make only changes needed to satisfy the specification.
- Add focused tests for the agreed behavior and edge cases, and run the relevant validation.
- Update the specification with implementation/verification notes and set status to `implemented` only after the requested behavior is complete and validation results are recorded. If blocked or validation fails, report that plainly and do not claim completion.
- Record any new material developer decisions in `DECISIONS.md`.
