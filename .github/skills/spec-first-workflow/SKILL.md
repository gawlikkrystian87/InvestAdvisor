---
name: spec-first-workflow
description: Clarify a requested change with the developer, record an agreed specification and decisions under spec/, and wait for an explicit implementation request before changing application code.
---

# Specification-first workflow

Use this workflow for a new feature, a behavior change, or a request to define work before implementation. The specification phase is a conversation and documentation task, not a coding task.

When an IAA task identifier is known, move its Jira issue to `In Progress`
(`W toku`) as soon as work on the task begins. This includes specification,
investigation, and planning; do not wait for implementation. If the transition
cannot be made, report the blocker and do not claim the issue was updated.

## 1. Interview before deciding

Treat the developer as the decision-maker, not as someone who has implicitly
approved the assistant's preferred implementation. A request to implement a
task authorizes work only within decisions already explicit in the request,
repository requirements, or developer-approved specification.

Before writing a specification or changing code:

- Separate requirements that are already mandated from choices the repository
  leaves open. Examples of open choices include languages, frameworks,
  databases, hosting patterns, module boundaries, and plugin discovery.
- For each material open choice, explain the viable options, trade-offs, and
  your recommendation. Do not record a recommendation as an agreement.
- Ask the developer to choose using the `ask_user` tool. Ask focused questions
  in manageable groups; for large design spaces, conduct the interview over
  multiple turns rather than presenting a long questionnaire.
- Continue until the developer explicitly chooses or approves each
  implementation-blocking decision. Silence, a request to implement, or
  acceptance of one choice does not approve the others.
- An implementation request authorizes only choices already explicit in the
  request or approved specification. It is not permission to fill material
  gaps with defaults, even when a choice appears conventional or low-risk.
  Stack versions, runtime support windows, project/container topology, and
  dependency selections are material when they affect compatibility, support,
  deployment, or future work.
- Verify time-sensitive claims, especially lifecycle and support status,
  against current authoritative information before proposing a version
  decision. Do not treat an installed SDK or an "LTS" label alone as evidence
  that a version meets the requested support window.
- Before implementation, compare each planned material choice with the
  developer-approved decisions. If a necessary choice is absent or conflicts,
  stop and ask with `ask_user`; do not edit application, build, container, or
  dependency files while waiting.
- Keep any unapproved recommendation labeled as a proposal and list it as an
  open question. Never label it an agreed approach, accepted ADR, or confirmed
  developer decision.
- If the developer declines or cannot decide, do not guess. Record the open
  item and keep the specification status `IN PROGRESS` while specification
  work remains unresolved; use `NEW` only before specification work starts.
  Stop before implementation if the open choice affects the implementation.

Do not create task specification files until the task can be named and its
initial scope is clear. If a necessary decision is still open, ask before
recording a specification as complete.

## 2. Understand the task

- Inspect relevant repository documentation and existing implementation when available. Treat `requirements/REQUIREMENTS.md` as product context, not as permission to implement unrelated requirements.
- Establish the problem, intended users, desired outcome, current behavior, scope, and explicit non-goals.
- Clarify observable behavior, acceptance criteria, constraints, dependencies, compatibility, data/privacy implications, and important failure or edge cases.
- Do not ask again about decisions already made explicitly in the request,
  requirements, or conversation.
- Use the `grill-me` skill when the developer asks to be interviewed, wants
  help clarifying a broad idea, or when several material choices need a
  deliberate conversational walkthrough.

Do not modify application code, tests, build configuration, or unrelated
documentation during specification work.

## 3. Record the specification

Only after the developer has approved the approach, create
`spec/<task-slug>/` using a short, descriptive kebab-case name. Include:

- `SPEC.md` — the agreed problem, behavior, scope, constraints, and criteria.
- `DECISIONS.md` — developer decisions, rationale, and relevant consequences.

Use English for technical specification files. Keep them focused on this task.

`SPEC.md` should contain:

1. A `## Status` section immediately after the title, with one uppercase value
   on the following line: `NEW`, `IN PROGRESS`, `READY FOR IMPLEMENTATION`, or
   `IMPLEMENTED`.
2. Context/problem and intended outcome.
3. Scope and non-goals.
4. Agreed behavior and approach, including relevant interfaces or data-flow details.
5. Acceptance criteria written so they can be verified.
6. Constraints, dependencies, edge cases, and risks.
7. Open questions, if any.
8. Implementation and verification notes, initially marked not started.

`DECISIONS.md` should list each material developer decision with its date (when known), the decision, rationale, and consequences. Include alternatives considered when they help explain the choice. Record unresolved items as open questions, not decisions. Do not invent dates, decisions, or rationale.

Use uppercase specification statuses independently of Jira statuses:

- `NEW`: the task has been recorded, but specification work has not started.
- `IN PROGRESS`: the task scope or approach is being clarified or documented.
- `READY FOR IMPLEMENTATION`: scope, approach, and acceptance criteria are
  agreed and clear enough to implement.
- `IMPLEMENTED`: the requested implementation is complete and verified.

Keep the spec at `READY FOR IMPLEMENTATION` while implementation work is
underway. Set it to `IMPLEMENTED` only after implementation and applicable
verification are complete. A specification may be refined later; preserve the
decision history and update the status and documents accordingly.

## 4. Stop after specification

Once the specification is recorded, summarize its location and current status. Make no application-code changes and do not begin implementation unless the developer explicitly requests implementation based on that specification. Requests to discuss, inspect, or revise the specification alone do not authorize coding.

## 5. Implement only on explicit request

When implementation is explicitly requested:

- Read the task's `SPEC.md` and `DECISIONS.md` first. Confirm any conflicts with the developer before proceeding; do not silently change agreed behavior.
- Recheck that material implementation choices are explicitly approved. An
  implementation request does not resolve open decisions recorded in the
  specification.
- Keep the spec status at `READY FOR IMPLEMENTATION` while coding is underway;
  this status describes the specification, not Jira's implementation status.
- Keep the matching Jira issue in project `IAA` synchronized with the task;
  its transition to `In Progress` should already have happened when task work
  began, including during specification.
- Follow repository instructions and existing code patterns. Make only changes needed to satisfy the specification.
- Add focused tests for the agreed behavior and edge cases, and run the relevant validation.
- Update the specification with implementation/verification notes and set
  status to `IMPLEMENTED` only after the requested behavior is complete and
  validation results are recorded. If blocked or validation fails, report that
  plainly and do not claim completion.
- After each successful commit, transition the matching Jira issue to `In Review`.
  Do not transition it to Done without a separate review decision.
- Record any new material developer decisions in `DECISIONS.md`.
