---
name: grill-me
description: Interview the developer to clarify goals, constraints, and choices before proposing or implementing a solution.
---

# Grill-me interview

Use this skill when the developer asks to be interviewed or when a task has
important unanswered product or implementation choices. The aim is to help the
developer make informed decisions, not to make decisions on their behalf.

## Interview rules

- Inspect available requirements and repository context first, so questions
  are about genuine gaps rather than facts already recorded.
- Separate fixed requirements from open decisions. Do not treat an assistant
  recommendation, common practice, or task implementation request as approval.
- Ask with the `ask_user` tool. Never ask questions as plain-text questions in
  the assistant response.
- Explain the consequence of each material choice, offer a small set of
  reasonable options, and give a concise recommendation with rationale.
- Ask a few related questions at a time. For a broad task, interview in rounds:
  goals and scope first, then behavior and constraints, then technical choices
  and acceptance criteria.
- Do not present a long form that forces premature decisions. Ask follow-up
  questions only where an answer changes the plan or implementation.
- Keep confirmed decisions, assumptions, and open questions distinct. Record a
  choice as confirmed only after the developer explicitly selects or approves
  it.
- If the developer is unsure, explain the trade-offs and leave the choice open
  rather than silently selecting a default.
- Respect a declined or cancelled interview. Do not proceed with changes that
  depend on unanswered choices.

## Completion

Summarize what is now agreed, what remains open, and the next step. If used as
part of `spec-first-workflow`, only the developer-approved choices may be
written as decisions; do not begin implementation unless explicitly requested.
