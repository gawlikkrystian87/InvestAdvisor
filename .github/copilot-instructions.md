# Repository instructions

## Change workflow

- For a new feature or behavior change, use the `spec-first-workflow` skill before implementation.
- Clarify the requested behavior and agree on an approach with the developer before creating a specification.
- Specification work must not change application code. Create or update only the task's files under `spec/<task-slug>/`.
- Do not implement a specification unless the developer explicitly asks for implementation. A request to discuss, review, or refine a specification is not authorization to change code.
- Record developer decisions and their rationale in the task's `DECISIONS.md`. Keep unresolved questions visible; do not silently turn assumptions into decisions.
- Mark a task `spec done` only when its scope, approach, and acceptance criteria are clear and recorded. Mark it `implemented` only after requested implementation and applicable verification are complete.

## Engineering practices

- Inspect relevant code, tests, and documentation before changing behavior. Follow existing architecture, naming, formatting, localization, and error-handling patterns.
- Make the smallest cohesive change that fully addresses the request. Avoid unrelated cleanup, duplicated logic, speculative abstractions, and unnecessary dependencies.
- Keep code readable and maintainable: use clear names, small cohesive units, explicit control flow, and appropriate types. Prefer existing helpers and domain types over casts or duplicated implementations.
- Preserve existing behavior except where the agreed specification requires a change. Handle invalid input and failures explicitly; do not hide errors behind broad catches, silent defaults, or success-shaped fallbacks.
- Add or update focused tests for changed behavior and its important edge cases. Run the smallest relevant test, lint, or build command and report any validation that could not be completed.
- Update documentation directly related to the behavior. Keep technical documentation in English and user-facing application text in Polish, consistent with the requirements.
- Keep secrets and personal financial data out of source, logs, test fixtures, and external services unless explicitly required and safely handled.
