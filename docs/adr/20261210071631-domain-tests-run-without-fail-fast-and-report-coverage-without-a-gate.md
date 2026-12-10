# Domain tests run without fail-fast and report coverage without a gate

## Status
Accepted

## Context
Story 61 AC9 and NFR6 require one run, locally and in CI, to report every failing test, with
`xunit.runner.json` setting `"parallelizeTestCollections": true` and no fail-fast. Task 75
recommends publishing test results from CI. The story's coverage answer is to report
`NutriTrack.Domain` coverage in the CI job summary with no hard gate. The scope rule forbids new
dependencies unless needed; `coverlet.collector` is already referenced. NFR2 forbids tests that
depend on wall-clock time, while ADR
`20261210065319-nutrition-totals-use-decimal-and-round-once-half-away-from-zero-at-two-decimals`
records "under 1 ms for 1,000 entries" as a consequence that an existing Stopwatch test enforces.

## Decision
`NutriTrack.Tests/xunit.runner.json` (copied to output) sets `stopOnFail: false` and
`parallelizeTestCollections: true`, and a test parses the embedded copy so the settings cannot
regress silently. CI's `build-and-test` job runs `dotnet test` with a TRX logger and XPlat Code
Coverage, uploads `TestResults/**` with `if: always()`, and writes the Domain line and branch rates
to the job summary with an inline `python3` step (no new action or tool, no threshold). The timing
test is kept and isolated in a non-parallel `Timing` collection as a stated exception to NFR2.

## Consequences
- A deliberately broken rule reports every failing test in one run; any failure still fails the job.
- Coverage is visible on every run but never fails it; adding a gate later is a one-line change.
- The summary script relies on the cobertura format and on `python3` being present on
  `ubuntu-latest`; if no report is found it writes a note instead of failing.
- The timing test still reads the clock (best of five reads, run alone). If it proves flaky on CI
  hardware, revisit it in a new ADR rather than loosening it silently.
- Alternatives declined: a ReportGenerator GitHub Action or a dotnet local-tool manifest (both add
  a dependency for a report the story does not gate on); deleting the timing test (removes a guard
  of a recorded decision that Story 61 does not ask to remove).
