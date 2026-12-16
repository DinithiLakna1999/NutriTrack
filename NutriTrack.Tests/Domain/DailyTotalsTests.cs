using NutriTrack.Domain;
using NutriTrack.Domain.Common;
using static NutriTrack.Tests.Domain.TestData;

namespace NutriTrack.Tests.Domain;

/// <summary>
/// The round-once rule: sum at full precision, then round once to 2 dp half away from zero.
/// The 0.005 and 0.004 cases fail under per-entry rounding; the 12.345 case fails under
/// banker's rounding (MidpointRounding.ToEven).
/// </summary>
public class DailyTotalsTests
{
    [Fact]
    public void Totals_EmptyLog_AreZero()
    {
        var totals = DailyLog.Create(UserA, March1).Totals;

        Assert.Equal(MacroNutrients.Zero, totals);
        Assert.Equal(0.00m, totals.Calories);
    }

    [Fact]
    public void Totals_ThreeExactEntries_SumThenRoundOnce()
    {
        var log = DailyLog.Create(UserA, March1);
        log.AddEntry(EntryWith(new MacroNutrients(12.345m, 1.111m, 2.5m, 0.125m)));
        log.AddEntry(EntryWith(new MacroNutrients(0.004m, 1.111m, 2.5m, 0.125m)));
        log.AddEntry(EntryWith(new MacroNutrients(0.001m, 1.111m, 2.5m, 0.125m)));

        var totals = log.Totals;

        // 12.350 -> 12.35; 3.333 -> 3.33; 7.5 -> 7.50; 0.375 -> 0.38 (half away from zero).
        Assert.Equal(new MacroNutrients(12.35m, 3.33m, 7.50m, 0.38m), totals);
        Assert.Equal(totals, log.Totals);
        Assert.Equal(totals, log.Totals);
    }

    [Fact]
    public void Totals_SingleMidpointEntry_RoundsAwayFromZero()
    {
        var log = DailyLog.Create(UserA, March1);
        log.AddEntry(EntryWithCalories(12.345m));

        // Banker's rounding would give 12.34.
        Assert.Equal(12.35m, log.Totals.Calories);
    }

    [Fact]
    public void Totals_TenEntriesOfHalfACent_RoundsSumOnceTo005()
    {
        var log = DailyLog.Create(UserA, March1);
        for (var i = 0; i < 10; i++)
        {
            log.AddEntry(EntryWithCalories(0.005m));
        }

        // Per-entry rounding would give 10 x 0.01 = 0.10.
        Assert.Equal(0.05m, log.Totals.Calories);
    }

    [Fact]
    public void Totals_ThreeEntriesOfFourThousandths_RoundsSumOnceTo001()
    {
        var log = DailyLog.Create(UserA, March1);
        for (var i = 0; i < 3; i++)
        {
            log.AddEntry(EntryWithCalories(0.004m));
        }

        // Per-entry rounding would give 3 x 0.00 = 0.00.
        Assert.Equal(0.01m, log.Totals.Calories);
    }

    [Fact]
    public void Totals_AfterAddThenRemove_EqualRemainingEntries()
    {
        var log = DailyLog.Create(UserA, March1);
        var keep1 = EntryWith(new MacroNutrients(100m, 10m, 20m, 5m));
        var removed = EntryWith(new MacroNutrients(250m, 1m, 2m, 3m));
        var keep2 = EntryWith(new MacroNutrients(0.255m, 0m, 0m, 0m));
        log.AddEntry(keep1);
        log.AddEntry(removed);
        log.AddEntry(keep2);

        log.RemoveEntry(removed.Id);

        Assert.Equal((keep1.Nutrition + keep2.Nutrition).Round(2), log.Totals);
        Assert.Equal(new MacroNutrients(100.26m, 10m, 20m, 5m), log.Totals);
    }

    [Fact]
    public void Totals_ScaledSnapshots_SumTheScaledValues()
    {
        var log = DailyLog.Create(UserA, March1);
        log.AddEntry(MealEntry.Create(GreekYoghurt(), 150m, UserA, March1, CreatedAt));
        log.AddEntry(MealEntry.Create(GreekYoghurt(), 50m, UserA, March1, CreatedAt));

        Assert.Equal(new MacroNutrients(118m, 20m, 7.2m, 0.8m), log.Totals);
    }

    [Fact]
    public void Totals_SameEntriesInAnyInsertionOrder_AreIdentical()
    {
        // Mixed scales: a scaled snapshot (33 g of Greek yoghurt = 19.47 / 3.3 / 1.188 / 0.132),
        // a midpoint-prone 12.345 kcal and a sub-cent 0.004 kcal. Exact sum: 31.819 / 3.3 /
        // 1.188 / 0.132, rounded once half away from zero.
        // This pins the order contract; per-entry rounding is caught by the 0.005 x 10 and
        // 0.004 x 3 tests, and banker's rounding by the 12.345 midpoint test.
        var expected = new MacroNutrients(31.82m, 3.30m, 1.19m, 0.13m);
        MealEntry[] entries = [AMealEntry(GreekYoghurt(), 33m), EntryWithCalories(12.345m), EntryWithCalories(0.004m)];
        int[][] orders = [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];

        var totals = orders.Select(order => LogWith(order.Select(i => entries[i]).ToArray()).Totals).ToList();

        Assert.All(totals, t => Assert.Equal(totals[0], t));
        Assert.All(totals, t => Assert.Equal(expected, t));
    }

    [Fact]
    public void Totals_ReadRepeatedly_ReturnsIdenticalValue()
    {
        var log = LogWith(
            EntryWith(new MacroNutrients(12.345m, 1.111m, 2.5m, 0.125m)),
            EntryWith(new MacroNutrients(0.004m, 1.111m, 2.5m, 0.125m)),
            EntryWith(new MacroNutrients(0.001m, 1.111m, 2.5m, 0.125m)));
        var expected = new MacroNutrients(12.35m, 3.33m, 7.50m, 0.38m);

        var reads = Enumerable.Range(0, 5).Select(_ => log.Totals).ToList();

        Assert.All(reads, r => Assert.Equal(expected, r));
        Assert.Equal(3, log.Entries.Count);
    }
}
