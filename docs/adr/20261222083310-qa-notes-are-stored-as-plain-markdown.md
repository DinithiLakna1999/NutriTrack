# QA notes are stored as plain Markdown

## Status
Accepted

## Context
QA notes need a storage format. They must be reviewable as ordinary git diffs, render on GitHub
without extra tooling, and add no dependency (project guideline: add packages only when the current
step needs them). Story 119 is a QA test story and names the file `qa/notes.md`.

## Decision
QA notes are plain Markdown (`.md`, CommonMark, UTF-8, LF) files under `qa/`, with no schema, no
front-matter and no generator.

## Consequences
- No tooling to install or maintain; notes are diffed and reviewed like any other text.
- Notes are not structured data, so they cannot be queried or validated by machine.
- This is a convention only: no test or CI step enforces it (`NutriTrack.Tests` has no test that
  scans `docs/adr` or `qa/`).
- `.dockerignore` lists `*.md`, but that pattern matches only root-level files, so `qa/notes.md`
  is still sent in the Docker build context (checked with a `FROM scratch` / `COPY . /` build). Add
  `qa/` to `.dockerignore` if the notes must stay out of images.

## Alternatives
- YAML or JSON: structured, but harder to read and write as prose.
- A wiki or Azure Boards: outside the repository, so not versioned with the code.
- AsciiDoc: needs new tooling to render and check.
