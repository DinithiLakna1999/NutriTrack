# NutriTrack domain model

Status: implemented in `NutriTrack.Domain` (Story 60). Decisions are recorded in `docs/adr/`:

- [20261210065317-meal-entry-stores-a-nutrition-snapshot-not-a-food-reference](adr/20261210065317-meal-entry-stores-a-nutrition-snapshot-not-a-food-reference.md)
- [20261210065318-one-daily-log-per-user-and-date-enforced-by-aggregate-and-persistence-key](adr/20261210065318-one-daily-log-per-user-and-date-enforced-by-aggregate-and-persistence-key.md)
- [20261210065319-nutrition-totals-use-decimal-and-round-once-half-away-from-zero-at-two-decimals](adr/20261210065319-nutrition-totals-use-decimal-and-round-once-half-away-from-zero-at-two-decimals.md)
- [20261210065320-domain-rule-violations-use-one-exception-with-stable-string-codes](adr/20261210065320-domain-rule-violations-use-one-exception-with-stable-string-codes.md)

Provenance: this code was AI-drafted under the Feature 51 waiver of the `CLAUDE.md` rule that the
learner writes the C#, and awaits the learner's review before merge.

## Types

```mermaid
classDiagram
    class Food {
        +FoodId Id
        +string Name
        +ServingUnit ServingUnit
        +decimal ServingSize
        +MacroNutrients NutritionPerServing
        +Create(name, unit, size, nutrition)$ Food
        +WithCorrectedDetails(name, unit, size, nutrition) Food
    }
    class MealEntry {
        +MealEntryId Id
        +UserId UserId
        +FoodId FoodId
        +LogDate Date
        +DateTime CreatedAtUtc
        +string DisplayName
        +ServingUnit ServingUnit
        +decimal Quantity
        +MacroNutrients Nutrition
        +Create(food, quantity, userId, date, createdAtUtc)$ MealEntry
    }
    class DailyLog {
        +UserId UserId
        +LogDate Date
        +IReadOnlyList~MealEntry~ Entries
        +MacroNutrients Totals
        +Create(userId, date)$ DailyLog
        +AddEntry(entry)
        +RemoveEntry(id) bool
    }
    class MacroNutrients {
        <<readonly record struct>>
        +decimal Calories
        +decimal Protein
        +decimal Carbs
        +decimal Fat
        +Scale(factor) MacroNutrients
        +Round(decimals) MacroNutrients
    }
    DailyLog "1" o-- "*" MealEntry : entries
    MealEntry ..> Food : copied from at Create (no reference kept)
    Food --> MacroNutrients
    MealEntry --> MacroNutrients
```

Value types in `NutriTrack.Domain.Common`: `UserId` (string from the auth token, trimmed, ordinal
equality), `FoodId` and `MealEntryId` (Guid, `New()`), `LogDate` (the user's local calendar date
over `DateOnly`; time-zone resolution belongs to the API layer), `ServingUnit` (trimmed, case kept).
Each has a validating `From` and an `IsEmpty` that is true for its `default` value, because a
struct's `default` cannot be prevented; the aggregates reject empty values with their own codes.

`Food`, `MealEntry` and `DailyLog` are sealed classes (not records, so `with` cannot skip
validation) with get-only properties and private constructors.

## 1. Snapshot, not reference

`MealEntry.Create` copies the food's id, name and serving unit and stores
`food.NutritionPerServing.Scale(quantity / food.ServingSize)`. The quantity is in the food's
serving unit: 150 g of a 100 g / 59 kcal / 10 g protein food stores 88.5 kcal and 15 g protein.
Nothing is rounded here. `MealEntry` has no field or property of type `Food`; that absence is
what makes the snapshot a snapshot, and a reflection test enforces it.

Why: a user may correct a food (a typo, new packaging data). Historical days must not silently
change. Trade-off: a corrected food does not fix past entries. A future "recalculate" would be an
explicit command that creates replacement entries from the corrected food, never a silent update.

A correction is `food.WithCorrectedDetails(...)`, which returns a new, validated `Food` with the
same `Id`; `Food` itself is immutable.

## 2. One log per (user, date)

What the aggregate guarantees: `DailyLog.Create(userId, date)` needs both values, and `AddEntry`
only accepts entries of the same user and date, each `MealEntryId` at most once. Everything is
checked before the list changes, so a rejected add leaves the log unchanged.

What it does **not** guarantee: that only one `DailyLog` exists for a (user, date). The domain has
no view across instances. Persistence must enforce it:

- PostgreSQL: a unique index / composite key on `(user_id, log_date)`.
- Cosmos DB: partition key `/userId` and a document id derived from the date, so a second log for
  the same day collides with the first.

## 3. Rounding: decimal everywhere, round once

All nutrition values are `decimal` (no `double` or `float`; a reflection test checks every Domain
type). `DailyLog.Totals` sums every entry at full precision and then calls
`MacroNutrients.Round(2)` exactly once, using `MidpointRounding.AwayFromZero`. It is computed on
each read, O(n), with no allocation.

| Entries (kcal) | Round once (rule) | Per-entry rounding | Banker's rounding once |
|---|---|---|---|
| ten x 0.005 | 0.05 | 0.10 | 0.05 |
| 0.004 x 3 | 0.01 | 0.00 | 0.01 |
| 12.345 + 0.004 + 0.001 | 12.35 | 12.35 | 12.35 |
| 12.345 | 12.35 | 12.35 | 12.34 |

The same 2 dp rule applies to calories and to every macro (story decision; revisit if the UI needs
labelling-style formatting).

## Error codes

Every rule throws `DomainRuleViolationException` with a stable `Code` from `DomainErrorCodes`.
Tests assert the code, never the message. A `null` argument (`food` or `entry`) is a programming
error and throws `ArgumentNullException`, not a domain code.

| Code | Thrown by | Condition |
|---|---|---|
| `FOOD_NAME_REQUIRED` | `Food.Create`, `WithCorrectedDetails` | name null, empty or whitespace |
| `FOOD_SERVING_UNIT_REQUIRED` | `Food.Create`, `WithCorrectedDetails`, `ServingUnit.From` | unit null, empty or whitespace |
| `FOOD_SERVING_SIZE_INVALID` | `Food.Create`, `WithCorrectedDetails` | serving size <= 0 |
| `FOOD_NUTRITION_INVALID` | `Food.Create`, `WithCorrectedDetails` | calories <= 0 or > 9,000, or protein, carbs or fat < 0 |
| `MEAL_IDENTITY_REQUIRED` | `MealEntry.Create` | user id empty or date default |
| `MEAL_QUANTITY_NON_POSITIVE` | `MealEntry.Create` | quantity <= 0 |
| `MEAL_CREATED_AT_INVALID` | `MealEntry.Create` | `createdAtUtc.Kind` is not `Utc` (includes `default(DateTime)`) |
| `DAILYLOG_IDENTITY_REQUIRED` | `DailyLog.Create` | user id empty or date default |
| `DAILYLOG_USER_MISMATCH` | `DailyLog.AddEntry` | entry belongs to another user |
| `DAILYLOG_DATE_MISMATCH` | `DailyLog.AddEntry` | entry is for another date |
| `DAILYLOG_DUPLICATE_ENTRY` | `DailyLog.AddEntry` | an entry with the same id is already present (including the same instance) |
| `USER_ID_REQUIRED` | `UserId.From` | value null, empty or whitespace |
| `ENTITY_ID_REQUIRED` | `FoodId.From`, `MealEntryId.From` | `Guid.Empty` |
| `LOG_DATE_REQUIRED` | `LogDate.From` | `default(DateOnly)` |

Check order (the first failing check wins):

- `Food`: name, unit, serving size, nutrition.
- `MealEntry.Create`: food not null, identity, quantity, `createdAtUtc` kind.
- `DailyLog.AddEntry`: entry not null, user, date, duplicate id.

`Food.MaxCaloriesPerServing = 9000m`: above that a serving is treated as a data-entry error;
exactly 9,000 is valid.

## Dependency guard

`NutriTrack.Domain.csproj` has no `PackageReference`, `ProjectReference` or `FrameworkReference`,
removes the `System.Net.Http` and `System.IO` implicit usings, and treats nullable warnings as
errors. Two guards enforce this:

- **At build time**, the root `Directory.Build.targets` fails restore and build when the Domain
  declares any `ProjectReference` or `PackageReference` (SDK-injected implicit packages aside), with
  an error naming the reference. It also enforces the other project boundaries; see
  [architecture/modular-monolith-boundaries.md](architecture/modular-monolith-boundaries.md). It does
  not check `FrameworkReference`.
- **In `dotnet test`**, tests in `NutriTrack.Tests/Architecture/` fail CI's `build-and-test` job.
  They check the Domain project file, `Directory.Build.props` and `Directory.Build.targets` for
  reference elements (including `FrameworkReference`), the compiled assembly's references (base class
  library only), and every Domain source line for Azure, EF Core, `Microsoft.Extensions`, ASP.NET
  Core and `System.Net.Http`. The files are embedded into the test assembly, so these tests read
  nothing from disk.

## Follow-ups

- A rehydration path for the persistence layer (for example an `internal` constructor that skips
  the factory). Deferred because nothing would call it yet.
- A quantity cap: a very large quantity times nutrition could overflow `decimal`
  (`OverflowException`); no realistic meal comes close.
- `Scale(quantity / servingSize)` divides first, losing at most about 1e-27 versus
  multiplying first; that difference disappears under 2 dp rounding.
