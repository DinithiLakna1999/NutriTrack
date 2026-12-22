# QA notes are stored as plain Markdown

## Status
Accepted

## Context
Story 119 is a QA test story (safe to delete) that asks for one small text file, `qa/notes.md`,
recording how QA notes are stored. A storage format has to be chosen for those notes. The QA files
already in the repository root (`qa-rules.md`, `qa-advisory.md`, `qa-clean.md`, `qa-conflict.md`,
`qa-external.md`) are one-line plain Markdown files. The story forbids code changes, and
`CLAUDE.md` asks that packages and infrastructure are added only when a build-order step needs them.

## Decision
QA notes are stored as plain Markdown (CommonMark, UTF-8, LF line endings, final newline, as set
for all files by the `[*]` section of `.editorconfig`) in `qa/notes.md`. No database, no JSON or
YAML schema and no new dependency is used.

## Alternatives
- **JSON or YAML.** Rejected: harder to read in a git diff, and it would need a schema to mean
  anything, which a short QA note does not justify.
- **A wiki or Azure Boards.** Rejected: it lives outside the repository, so the notes would not be
  versioned with the branch and pull request they describe.
- **A database (PostgreSQL or Cosmos DB).** Rejected: unnecessary infrastructure, against the
  `CLAUDE.md` rule to add infrastructure only when a build-order step needs it.

## Consequences
- Notes are diffed and reviewed with git like any other file.
- There are no structured fields, so the notes cannot be queried by a machine.
- The CLI image is unaffected: `.dockerignore` excludes `*.md` (and `docs/`), so neither file
  reaches the `Dockerfile` build context.
- `qa/` is not part of `NutriTrack.slnx`, so `dotnet build`, `dotnet test` and both CI jobs ignore it.
- Nothing enforces this: no test checks the format or location of QA notes. It is a convention,
  not a guarded rule.
- If Story 119 is removed, delete `qa/notes.md` and this ADR together.
