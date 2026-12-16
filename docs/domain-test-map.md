# Domain rule to test map

This note maps every documented domain rule and error code to the test methods that enforce it,
so a reviewer can check coverage of the specification in minutes. The rules themselves are
described in [domain-model.md](domain-model.md); the decisions behind them are in `docs/adr/`.

Provenance: the tests were written by the AI pipeline under the Feature 51 owner waiver. That
waiver explicitly overrides the Story 61 process note (and the `CLAUDE.md` rule) that the learner
writes the C# test code. The [learner review checklist](#learner-review-checklist) below is the
review the learner should do before merge.

Test methods are cited as `Class.Method`. Classes live in `NutriTrack.Tests/Domain/` and
`NutriTrack.Tests/Architecture/`. Names follow `Method_Scenario_ExpectedBehaviour`; the one
exception, `ImmutabilityTests.MealEntry_holds_no_reference_to_Food`, keeps its name because
ADR `20261210065317-meal-entry-stores-a-nutrition-snapshot-not-a-food-reference` cites it.

## Error codes

All 14 constants in `DomainErrorCodes`. The Story 61 text lists nine; the five marked *added*
were introduced by the Story 60 implementation (see the error-code table in domain-model.md).
Every code is also thrown by its own trigger in
`DomainErrorCodesTests.DomainErrorCodes_EachCode_IsThrownByItsRule`.

| Rule | Code | Enforcing test(s) | Story 60 AC | Story 61 AC |
|---|---|---|---|---|
| Food name is required (null, empty, whitespace) | `FOOD_NAME_REQUIRED` | `FoodTests.Create_BlankName_ThrowsFoodNameRequired`, `FoodTests.WithCorrectedDetails_InvalidValues_ThrowsSameCodesAsCreate` | AC1 | AC2 |
| Serving unit is required (null, empty, whitespace) | `FOOD_SERVING_UNIT_REQUIRED` | `FoodTests.Create_BlankServingUnit_ThrowsFoodServingUnitRequired`, `ValueTypeTests.ServingUnitFrom_Blank_ThrowsFoodServingUnitRequired` | AC1 | AC2 |
| Calories > 0 and <= 9,000; protein, carbs, fat >= 0 (rejected rows: 0, -1, 9000.01, 9001, each macro -0.1) | `FOOD_NUTRITION_INVALID` | `FoodTests.Create_InvalidNutrition_ThrowsFoodNutritionInvalid`; accepted bounds: `FoodTests.Create_CaloriesJustAboveZero_IsAccepted`, `FoodTests.Create_CaloriesAtUpperBoundWithZeroMacros_IsAccepted` | AC1 | AC2 |
| Serving size > 0 (*added*) | `FOOD_SERVING_SIZE_INVALID` | `FoodTests.Create_NonPositiveServingSize_ThrowsFoodServingSizeInvalid` | AC1 | AC7 |
| Meal quantity > 0 | `MEAL_QUANTITY_NON_POSITIVE` | `MealEntryTests.Create_NonPositiveQuantity_ThrowsMealQuantityNonPositive` | AC3 | AC4 |
| Meal entry needs a user id and a date | `MEAL_IDENTITY_REQUIRED` | `MealEntryTests.Create_EmptyUserId_ThrowsMealIdentityRequired`, `MealEntryTests.Create_DefaultDate_ThrowsMealIdentityRequired`, `MealEntryTests.Create_EmptyUserAndZeroQuantity_ThrowsIdentityBeforeQuantity` | AC3 | AC4 |
| `createdAtUtc` must be UTC (*added*) | `MEAL_CREATED_AT_INVALID` | `MealEntryTests.Create_NonUtcCreatedAt_ThrowsMealCreatedAtInvalid`, `MealEntryTests.Create_DefaultCreatedAt_ThrowsMealCreatedAtInvalid` | AC3 | AC7 |
| Daily log needs a user id and a date | `DAILYLOG_IDENTITY_REQUIRED` | `DailyLogTests.Create_EmptyUserId_ThrowsDailyLogIdentityRequired`, `DailyLogTests.Create_DefaultDate_ThrowsDailyLogIdentityRequired` | AC4 | AC5 |
| Entry must belong to the log's user; a rejected add leaves the log unchanged | `DAILYLOG_USER_MISMATCH` | `DailyLogTests.AddEntry_EntryForAnotherUser_ThrowsUserMismatchAndLeavesLogUnchanged`, `DailyLogTests.AddEntry_OtherUserAndOtherDate_ThrowsUserMismatchFirst` | AC4 | AC5 |
| Entry must be for the log's date; a rejected add leaves the log unchanged | `DAILYLOG_DATE_MISMATCH` | `DailyLogTests.AddEntry_EntryForAnotherDate_ThrowsDateMismatchAndLeavesLogUnchanged` | AC4 | AC5 |
| An entry is in a log at most once; a rejected add leaves the log unchanged | `DAILYLOG_DUPLICATE_ENTRY` | `DailyLogTests.AddEntry_SameInstanceTwice_ThrowsDuplicateEntryAndLeavesLogUnchanged` | AC4 | AC5 |
| User id is required (*added*) | `USER_ID_REQUIRED` | `ValueTypeTests.UserIdFrom_Blank_ThrowsUserIdRequired` | NFR5 | AC7 |
| Entity ids are not `Guid.Empty` (*added*) | `ENTITY_ID_REQUIRED` | `ValueTypeTests.EntityIdFrom_EmptyGuid_ThrowsEntityIdRequiredAndOthersRoundTrip` | NFR5 | AC7 |
| Log date is not `default` (*added*) | `LOG_DATE_REQUIRED` | `ValueTypeTests.LogDateFrom_DefaultDate_ThrowsLogDateRequiredAndOthersFormatIso` | NFR5 | AC7 |

## Rules without an error code

| Rule | Enforcing test(s) | Story 60 AC | Story 61 AC |
|---|---|---|---|
| Valid food gets a non-empty id and keeps every value | `FoodTests.Create_ValidValues_AssignsIdAndKeepsEveryValue` | AC1 | AC2 |
| Snapshot scales to the quantity: 150 g of 59 kcal / 10 g protein per 100 g stores 88.5 kcal / 15 g, keeps the FoodId | `MealEntryTests.Create_OneAndAHalfServings_ScalesSnapshotTo88Point5Kcal`, `MealEntryTests.Create_OneServing_SnapshotEqualsFoodValues` | AC2 | AC3 |
| Snapshot is stored unrounded | `MealEntryTests.Create_RecurringDecimalScale_SnapshotIsNotRounded` | AC2 | AC3 |
| Snapshot is immune to a later food correction (70 kcal per 100 g, same FoodId): entry and `DailyLog.Totals` unchanged | `MealEntryTests.Create_FoodCorrectedTo70KcalAfterLogging_SnapshotAndTotalsUnchanged` together with `ImmutabilityTests.MealEntry_holds_no_reference_to_Food` | AC2 | AC3 |
| No public mutator on `Food`, `MealEntry`, `DailyLog` (no setter, no `init`, not records, no mutable public field) | `ImmutabilityTests.Entities_PublicProperties_HaveNoSetterIncludingInit`, `ImmutabilityTests.Entities_Declaration_IsNotARecord`, `ImmutabilityTests.DomainTypes_PublicFields_AreNotMutable` | AC2, NFR4 | AC3 |
| Matching entry accepted exactly once | `DailyLogTests.AddEntry_MatchingEntry_AppearsExactlyOnce` | AC4 | AC5 |
| Empty log totals are 0.00 | `DailyTotalsTests.Totals_EmptyLog_AreZero` | AC5 | AC6 |
| Three exact entries: sum, then round once at 2 dp half away from zero | `DailyTotalsTests.Totals_ThreeExactEntries_SumThenRoundOnce` | AC5 | AC6 |
| Repeated reads return an identical value | `DailyTotalsTests.Totals_ReadRepeatedly_ReturnsIdenticalValue` | AC5 | AC6 |
| 10 x 0.005 = 0.05 (fails under per-entry rounding: 0.10) | `DailyTotalsTests.Totals_TenEntriesOfHalfACent_RoundsSumOnceTo005` | AC5 | AC6 |
| 0.004 x 3 = 0.01 (fails under per-entry rounding: 0.00) | `DailyTotalsTests.Totals_ThreeEntriesOfFourThousandths_RoundsSumOnceTo001` | AC5 | AC6 |
| 12.345 rounds to 12.35 (fails under banker's rounding: 12.34) | `DailyTotalsTests.Totals_SingleMidpointEntry_RoundsAwayFromZero`, `ValueTypeTests.MacroNutrientsRound_Midpoint_RoundsHalfAwayFromZero` | AC5 | AC6 |
| Insertion order does not change totals (all 6 orders, against an explicit expected value) | `DailyTotalsTests.Totals_SameEntriesInAnyInsertionOrder_AreIdentical` | AC5 | AC6 |
| Add then remove equals the remaining entries | `DailyTotalsTests.Totals_AfterAddThenRemove_EqualRemainingEntries`, `DailyLogTests.RemoveEntry_SameIdTwice_RemovesOnceThenReturnsFalse` | AC5 | AC6 |
| Decimal only: no `double`, `float` or `Half` member on any Domain type | `ImmutabilityTests.DomainTypes_Members_UseNoDoubleFloatOrHalf` | NFR3 | AC6 |
| Domain is dependency-free (project files, compiled references, source namespaces) | `DomainBoundaryTests.ProjectFiles_References_DeclareNoPackageProjectOrFramework`, `DomainBoundaryTests.DomainAssembly_References_AreBaseClassLibraryOnly`, `DomainBoundaryTests.DomainSources_Namespaces_IncludeNoInfrastructure` | AC6 | NFR4 |
| Domain references fail the build itself (Story 62 `Directory.Build.targets` guard; all boundary rules in [the boundaries note](architecture/modular-monolith-boundaries.md)) | `BoundaryGuardRuleTests.Guard_DomainReferencesApi_ReportsAc1Message`, `BoundaryGuardRuleTests.Guard_DomainReferencesAzureIdentity_ReportsPackageMessage`, `BoundaryGuardRuleTests.Guard_DomainWithThreeReferences_ReportsThreeDistinctErrors`, `BoundaryGuardBehaviourTests.Restore_DomainApiCycle_ReportsBoundaryErrorInsteadOfMsb4006` | - | - |
| Totals reads allocate nothing; 1,000 entries aggregate in under 1 ms | `DailyLogPerformanceTests.Totals_RepeatedReads_AllocateNothing`, `DailyLogPerformanceTests.Totals_ThousandEntries_AggregateInUnderOneMillisecond` | NFR2 | (see deviation below) |
| Codes are unique, UPPER_SNAKE, equal to their names, documented, one trigger each | `DomainErrorCodesTests.DomainErrorCodes_Catalogue_HasFourteenUniqueUpperSnakeCodesEqualToNames`, `DomainErrorCodesTests.DomainModelNote_EachCode_IsListed`, `DomainErrorCodesTests.Triggers_DeclaredCodes_MatchOneToOne` | NFR5 | AC7 |
| Exception contract: code required and kept unchanged; one sealed type | `DomainRuleViolationExceptionTests.Constructor_ValidCode_ExposesCodeUnchanged`, `DomainRuleViolationExceptionTests.Constructor_NullOrWhitespaceCode_ThrowsArgumentException`, `DomainRuleViolationExceptionTests.Type_Declaration_IsSealed` | NFR5 | AC7 |
| Tests name codes only through `DomainErrorCodes` constants and never read the exception message | `TestSuiteConventionTests.TestSources_ErrorCodeValues_AppearOnlyViaDomainErrorCodesConstants`, `TestSuiteConventionTests.TestSources_ExceptionMessage_IsNeverRead` | - | AC7 |
| Test names follow `Method_Scenario_ExpectedBehaviour` | `TestSuiteConventionTests.TestMethods_AllNames_FollowMethodScenarioExpectedBehaviour` | - | NFR3 |
| The runner never stops on the first failure | `TestSuiteConventionTests.RunnerConfig_FailFast_IsDisabledAndCollectionsParallel` | - | AC9 |
| This map covers every code and cites only tests that exist | `DomainErrorCodesTests.DomainTestMap_EveryDomainErrorCode_HasRowCitingATest`, `DomainErrorCodesTests.DomainTestMap_EveryReferencedTest_ExistsInTheSuite` | - | AC8 |

## What each test does and does not prove

- **Snapshot immunity is proved by two tests together.** The behavioural test corrects the food to
  70 kcal per 100 g and checks the entry still holds 88.5 kcal and the totals are unchanged; a
  snapshot re-derived from the corrected food would give 105 kcal. `Food` is immutable, so the
  original instance cannot change under the entry; the reflection test proves `MealEntry` holds no
  `Food` it could re-read later.
- **Order independence** pins the order contract. With these entries, per-entry rounding alone or
  banker's rounding alone happens to give the same value (only both together change it), so those
  defects are caught by the 0.005 x 10, 0.004 x 3 and 12.345 tests, not by this one.
- **Ids are random.** `FoodId.New()` and `MealEntryId.New()` mint Guids; tests never assert an id's
  value, only that it is not empty, that two ids differ, or that `From` round-trips a value.
- **Duplicate by id.** `DailyLog.AddEntry` rejects an entry whose id is already present, not only the
  same instance, but a different `MealEntry` instance with the same id cannot be built through the
  public API today. Only the same-instance case is tested; add the other case with the persistence
  rehydration path (and the Cosmos round-trip test) when it exists.

### Known deviation from Story 61 NFR2

`DailyLogPerformanceTests.Totals_ThousandEntries_AggregateInUnderOneMillisecond` reads a
`Stopwatch`, so it depends on wall-clock time. It is kept because it enforces the "under 1 ms for
1,000 entries" consequence of ADR
`20261210065319-nutrition-totals-use-decimal-and-round-once-half-away-from-zero-at-two-decimals`
(Story 60 NFR2). It uses the best of five reads and runs in the non-parallel `Timing` collection, so
the parallel collections cannot disturb it. Every other test is free of the clock, randomness in
asserted values, network, filesystem and environment variables (repository files are embedded into
the test assembly at build time).

## How to run

- Locally, from the repository root: `dotnet test`. Every test runs and every failure is reported;
  `NutriTrack.Tests/xunit.runner.json` sets `"stopOnFail": false` and
  `"parallelizeTestCollections": true`.
- CI (`.github/workflows/ci.yml`, job `build-and-test`): restore, Release build, then
  `dotnet test --no-build` with a TRX logger and coverage collection. Any failing test fails the job.
  The TRX file and coverage report are uploaded as the `test-results` artifact even when tests fail.
- Coverage: the job summary shows line and branch coverage for `NutriTrack.Domain`. It is reported
  only; there is no threshold.

## Learner review checklist

For each test:

- [ ] It fails if the rule is inverted or removed (try it: break the rule, run, see red).
- [ ] It asserts `DomainRuleViolationException.Code`, never the message.
- [ ] It names its code through `DomainErrorCodes`, never as a string literal.
- [ ] It checks one rule, and its name says which one (`Method_Scenario_ExpectedBehaviour`).
- [ ] It uses `TestData` builders, so the setup reads as intent.
- [ ] Decimal expectations are exact (`Assert.Equal` on `decimal`, no tolerance).

The Story 62 boundary-guard tests (`BoundaryGuardRuleTests`, `BoundaryGuardBehaviourTests` and the
helper `BoundaryGuardFixture` in `NutriTrack.Tests/Architecture/`) were written by the AI pipeline
under the same Feature 51 owner waiver. They test MSBuild, not domain rules, so the checklist above
does not fit them. Check instead:

- [ ] Each failure test asserts the exact message list, not just "some error" (break a message in
  `Directory.Build.targets` and see red).
- [ ] Each allowed case has a failing control in the same test, so a guard that never runs fails.
- [ ] Removing either `BeforeTargets` hook in `Directory.Build.targets` makes a test fail.

## Keeping it in sync

Two guards in `DomainErrorCodesTests` fail when this note drifts: one when a code in
`DomainErrorCodes` has no table row citing a test, and one when a cited `Class.Method` no longer
names a test in the suite (for example after a rename). Add a row when you add a rule.
