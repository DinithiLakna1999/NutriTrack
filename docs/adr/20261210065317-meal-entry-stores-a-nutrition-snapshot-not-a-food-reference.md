# MealEntry stores a nutrition snapshot, not a Food reference

## Status
Accepted

## Context
Users correct catalogue foods (typos, new packaging data). If a meal entry resolved its nutrition
through the current `Food`, every correction would silently rewrite historical daily totals, and
the user's record would stop being trustworthy (Story 60, AC2). The entry still needs to say which
food it came from, for traceability.

## Decision
`MealEntry.Create(food, quantity, userId, date, createdAtUtc)` copies the food's id, name and
serving unit and stores `food.NutritionPerServing.Scale(quantity / food.ServingSize)` at full
decimal precision; `MealEntry` holds no field or property of type `Food`. `Food` is immutable, and a
correction is expressed with `Food.WithCorrectedDetails(...)`, which returns a new validated
instance with the same `FoodId`.

## Consequences
- Correcting a food never changes past entries or past daily totals; a reflection test
  (`MealEntry_holds_no_reference_to_Food`) fails if a `Food` member is added to `MealEntry`.
- A corrected food does not fix history. A future "recalculate" must be an explicit command that
  creates replacement entries; it is not built.
- Stored entries duplicate the food name and unit; storage cost is small.
- `Food` has no mutator; the future persistence layer will need a rehydration path (follow-up in
  `docs/domain-model.md`).

## Alternatives
- Mutable `Food` with private setters and a `CorrectNutrition` method: rejected because the story
  requires all types to be immutable after construction (NFR4).
- Entry stores only `FoodId` and computes nutrition on read: rejected, it is exactly the drift the
  story forbids.
