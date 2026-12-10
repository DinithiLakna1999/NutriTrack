# Nutrition totals use decimal and round once, half away from zero, at two decimals

## Status
Accepted

## Context
Binary floating point drifts, and rounding each entry before summing accumulates error: ten
entries of 0.005 kcal would show 0.10 instead of 0.05. .NET's default `Math.Round` mode is
banker's rounding (ToEven), which turns 12.345 into 12.34, unlike what users expect. The story
answered the precision question: everything at 2 dp.

## Decision
All nutrition values are `decimal`. `MealEntry` stores unrounded values, and `DailyLog.Totals`
sums them at full precision and calls `MacroNutrients.Round(2)` exactly once, using
`MidpointRounding.AwayFromZero`, for calories and every macro alike.

## Consequences
- Totals are deterministic and free of accumulated rounding error; tests fail under per-entry or
  banker's rounding.
- `Totals` is recomputed on each read (O(n), allocation-free, under 1 ms for 1,000 entries).
- Labelling-style precision (calories 0 dp, macros 1 dp) is not supported; revisit if the UI needs
  it, as a projection concern.
- A reflection test rejects any `double`, `float` or `Half` member on Domain types.

## Alternatives
- Calories 0 dp, macros 1 dp: declined by the story's answer.
- Rounding stored snapshots: rejected, it causes the drift above.
