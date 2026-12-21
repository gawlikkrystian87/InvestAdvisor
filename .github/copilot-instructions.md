# Repository instructions

## Change workflow

- For a new feature or behavior change, use the `spec-first-workflow` skill before implementation.
- Jira project `IAA` is the canonical implementation backlog. Keep the Jira issue
  matching the IAA task identifier synchronized with work:
  - At the start of any work on an identified IAA task—including specification,
    investigation, planning, or implementation—move the issue to `In Progress`
    (`W toku`). Do not wait for implementation to begin.
  - After a commit is created successfully, move the issue to `In Review`
    (`W trakcie weryfikacji`) for the committed work.
  - Do not move the issue to Done; final review/merge status remains a separate
    decision.
  - If Jira access or the expected workflow transition is unavailable, report
    the blocker; never guess or claim the Jira status changed.
- Clarify the requested behavior and agree on an approach with the developer before creating a specification.
- Ask focused clarification and decision questions with the `ask_user` tool; do not ask questions as plain-text responses.
- An implementation request does not approve unresolved product or technical choices. Keep them open and do not implement work that depends on them until the developer decides.
- Treat implementation details that materially affect the stack, architecture, packaging, security, persistence, compatibility, or support window as unresolved unless the request or an approved specification explicitly decides them. Do not select a "reasonable default" and proceed: present concise options and trade-offs with `ask_user`, then wait for the developer's choice.
- Before recording a version choice, verify that it satisfies the task's support and compatibility requirements as of the current date. Do not infer current support from labels such as "LTS" or from the environment's installed SDKs.
- Do not create or modify application, build, container, or dependency files until every material choice required for those changes is explicitly approved and recorded in the task specification.
- Specification work must not change application code. Create or update only the task's files under `spec/<task-slug>/`.
- Do not implement a specification unless the developer explicitly asks for implementation. A request to discuss, review, or refine a specification is not authorization to change code.
- Record developer decisions and their rationale in the task's `DECISIONS.md`. Keep unresolved questions visible; do not silently turn assumptions into decisions.
- Keep each task's specification status in its `SPEC.md`, independently of
  Jira status. Put the status in a `## Status` section immediately after the
  title, with one uppercase value on the next line: `NEW` before specification
  work, `IN PROGRESS` while its scope or approach is being clarified,
  `READY FOR IMPLEMENTATION` once its scope, approach, and acceptance criteria
  are agreed, and `IMPLEMENTED` only after requested implementation and
  applicable verification are complete. Keep the spec at `READY FOR
  IMPLEMENTATION` while coding is underway.

## GitHub contribution workflow

- Use the `git-branch-push` skill for branch, commit, and push work, and the `github-pull-request` skill when preparing a pull request.
- Use only task branches named `feature/IAA-xxx_<keyword>`, with the exact IAA task ID and a keyword suffix of at most 15 characters.
- Never push to `master`. Pull requests may target `master`; this does not permit direct pushes to it.
- When creating a pull request, add concise inline comments to genuinely non-obvious changed code where an explanation would help reviewers. Do not add filler comments.
- A request to implement changes is not by itself authorization to push or create a pull request; the developer must explicitly request publishing.

## Engineering practices

- Inspect relevant code, tests, and documentation before changing behavior. Follow existing architecture, naming, formatting, localization, and error-handling patterns.
- Make the smallest cohesive change that fully addresses the request. Avoid unrelated cleanup, duplicated logic, speculative abstractions, and unnecessary dependencies.
- Keep code readable and maintainable: use clear names, small cohesive units, explicit control flow, and appropriate types. Prefer existing helpers and domain types over casts or duplicated implementations.
- Preserve existing behavior except where the agreed specification requires a change. Handle invalid input and failures explicitly; do not hide errors behind broad catches, silent defaults, or success-shaped fallbacks.
- Add or update focused tests for changed behavior and its important edge cases. Run the smallest relevant test, lint, or build command and report any validation that could not be completed.
- Update documentation directly related to the behavior. Keep technical documentation in English and user-facing application text in Polish, consistent with the requirements.
- Keep secrets and personal financial data out of source, logs, test fixtures, and external services unless explicitly required and safely handled.
