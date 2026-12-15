# Test methods follow Method_Scenario_ExpectedBehaviour, enforced by reflection

## Status
Accepted

## Context
Story 61 NFR3 requires 100% of tests to be named `Method_Scenario_ExpectedBehaviour` so the suite
reads as the domain's executable specification. The Story 60 suite used sentence-style names
(`Create_rejects_blank_name`). A convention that is only written down drifts. One existing name,
`MealEntry_holds_no_reference_to_Food`, is cited verbatim in the Consequences of the Accepted ADR
`20261210065317-meal-entry-stores-a-nutrition-snapshot-not-a-food-reference`, and Accepted ADRs are
not edited, so renaming that test would leave the recorded decision pointing at nothing. The new
`docs/domain-test-map.md` also cites tests by `Class.Method`, so every rename can make it stale.

## Decision
Every test method is renamed to three PascalCase segments, and
`TestSuiteConventionTests.TestMethods_AllNames_FollowMethodScenarioExpectedBehaviour` checks every
`[Fact]`/`[Theory]` in the test assembly by reflection, with exactly one asserted exemption: the
ADR-cited `MealEntry_holds_no_reference_to_Food`. Documents that cite tests are guarded too: two
tests in `DomainErrorCodesTests` fail when `docs/domain-test-map.md` misses a code or cites a
`Class.Method` that does not resolve to a test.

## Consequences
- A sentence-style or two-segment test name fails `dotnet test` and CI, with the offending names
  listed in the failure.
- NFR3 is met for every test except the single exemption, which is kept deliberately because the
  recorded snapshot decision names it; the exemption list is asserted to hold one entry that exists.
- Renaming a test cited by the map fails the map guard until the map is updated. ADRs are not
  scanned: a future ADR that cites a test by name must be checked by hand.
- The guard checks the shape of a name, not that the first segment names a real Domain member;
  contract tests such as `Type_Declaration_IsSealed` stay legal.
- Theory rows are not named; their data members keep their existing names.
