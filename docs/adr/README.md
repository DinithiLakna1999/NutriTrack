# Architecture Decision Records

New architecture decisions are recorded in this directory as `YYYYMMDDHHMMSS-kebab-title.md`, where the timestamp is the UTC time at which the record is written, to the second. The timestamp identifier needs no central allocator, sorts chronologically, and does not collide with records written by another branch or another agent in the same run.

Each record contains a title, `Status: Accepted`, Context, Decision, and Consequences. Cite a record by filename, including both the identifier and the slug, for example `ADR 20261104092605-layered-dependency-direction-and-http-boundary`. Never cite a bare identifier: the legacy numbered records are ambiguous because the same number can name several files.

The story-mandated `docs/architecture/0001-zero-cost-tooling-rationale.md` record keeps its original sequential name and location permanently. It is not renumbered, renamed, or re-timestamped. The two naming schemes coexist by design: legacy numbered records remain under `docs/architecture/`, and new records use this directory.
