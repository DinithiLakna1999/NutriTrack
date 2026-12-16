# Module reference boundaries are enforced by a Directory.Build.targets guard

## Status
Accepted

## Context
Story 62 asks for the modular-monolith rules (Domain references nothing; each
`NutriTrack.Infrastructure.*` references the Domain only; Api, Worker and Cli do not reference each
other; `NutriTrack.Tests` is exempt) to fail the build, with one actionable error per violating
reference, no file I/O, no `Exec`, no analyzer and no new package. The story hooks the check on
`PrepareForBuild`. Its tasks suggest an enumerated list of infrastructure projects (Tasks 76 and
78), the `Microsoft.Build` package for in-process tests (Task 77), and an `<MSBuild Error=... />`
task, which does not exist. Three facts constrain the design:

- AC1's own example, Domain -> Api, is a cycle (the Api already references the Domain). NuGet
  restore rejects it with `MSB4006` in `_GenerateRestoreProjectPathWalk`, before `PrepareForBuild`.
- `Error` with `ContinueOnError="ErrorAndContinue"` lists every violation but lets restore and
  compilation carry on, which breaks AC4 ("before compilation ... fails CI without running tests").
- The story's answered question chose "auto-derive by glob for zero-maintenance" for infrastructure
  projects. ADR-P6 (`20261210071631-domain-tests-run-without-fail-fast-and-report-coverage-without-a-gate`)
  declined new dependencies for tooling the story does not need.

## Decision
The root `Directory.Build.targets` defines one target, `_NutriTrackValidateBoundaries`, made only of
property, item and `Error` elements, that runs before both `_GenerateRestoreProjectPathWalk` and
`PrepareForBuild` unless `-p:_NutriTrackBoundaryCheckEnabled=false`. It classifies projects by
exact name (Domain, entry points, the `NutriTrack.Tests` exemption) and by the case-insensitive
prefix `NutriTrack.Infrastructure.`, compares references by `%(Filename)`, and reports each
violation with `ErrorAndContinue` except the last, which is a plain `Error` that stops the build;
there is no error code and no summary error, and `File` points at the offending `.csproj`. It is
tested out of process, by running `dotnet msbuild` against generated SDK-style projects inside
`dotnet test`.

This deliberately overrides parts of the story and its tasks:

- **Hook point:** the story's `PrepareForBuild`-only hook is kept, and the restore graph walk is
  added, because otherwise AC1's example prints `MSB4006` instead of our error.
- **Infrastructure list:** Tasks 76 and 78's enumerated list is replaced by the name prefix, as the
  story's answered question decided.
- **Tests:** Task 77's `Microsoft.Build` package option is not used; child-process fixtures exercise
  the real hooks with no new dependency.
- **Error mechanism:** the story's `<MSBuild Error>` task does not exist; the `Error` task is used.

## Consequences
- A forbidden reference fails `dotnet restore`, `dotnet build` and `dotnet test` locally and in CI,
  with no change to `.github/workflows/ci.yml`; every violation in a project is listed in one run.
- A new `NutriTrack.Infrastructure.X` library is checked with no edit. A new entry point (the future
  Functions project) must be added to `_NutriTrackEntryPoints`; until then, projects outside the
  rules are not checked.
- The restore hook depends on NuGet's internal target `_GenerateRestoreProjectPathWalk`. A test
  fails if a future SDK stops honouring it; a cyclic violation would then show `MSB4006` again.
- `FrameworkReference` is not checked by the guard; for the Domain, `DomainBoundaryTests` still
  fails `dotnet test` on one.
- The escape hatch `_NutriTrackBoundaryCheckEnabled=false` exists for tooling and experiments; it
  must not be set in project files or CI.
- The fixture tests start about 40 `dotnet msbuild` processes (about 20 s in parallel).
- Rules, limitations and how to extend them: `docs/architecture/modular-monolith-boundaries.md`.
