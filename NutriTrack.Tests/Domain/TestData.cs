using System.Diagnostics;
using NutriTrack.Domain;
using NutriTrack.Domain.Common;

namespace NutriTrack.Tests.Domain;

/// <summary>Shared, deterministic fixtures for the domain tests. Never uses the clock.</summary>
internal static class TestData
{
    public static readonly UserId UserA = UserId.From("user-a");
    public static readonly UserId UserB = UserId.From("user-b");

    public static readonly LogDate March1 = LogDate.From(new DateOnly(2025, 3, 1));
    public static readonly LogDate March2 = LogDate.From(new DateOnly(2025, 3, 2));

    public static readonly DateTime CreatedAt = new(2025, 3, 1, 12, 30, 0, DateTimeKind.Utc);

    public static readonly MacroNutrients GreekYoghurtNutrition = new(59m, 10.0m, 3.6m, 0.4m);

    /// <summary>The AC1 example: Greek yoghurt 0%, 100 g serving, 59 kcal, 10.0 / 3.6 / 0.4 g.</summary>
    public static Food GreekYoghurt() => Food.Create("Greek yoghurt 0%", "g", 100m, GreekYoghurtNutrition);

    /// <summary>An entry whose snapshot equals <paramref name="nutrition"/> exactly (serving size 1, quantity 1).</summary>
    public static MealEntry EntryWith(MacroNutrients nutrition, UserId? user = null, LogDate? date = null)
    {
        var food = Food.Create("Test food", "portion", 1m, nutrition);
        return MealEntry.Create(food, 1m, user ?? UserA, date ?? March1, CreatedAt);
    }

    /// <summary>An entry for user A on 2025-03-01 carrying exactly <paramref name="calories"/> kcal.</summary>
    public static MealEntry EntryWithCalories(decimal calories) => EntryWith(new MacroNutrients(calories, 0m, 0m, 0m));

    /// <summary>An empty log, by default for user A on 2025-03-01.</summary>
    public static DailyLog EmptyLog(UserId? user = null, LogDate? date = null) => DailyLog.Create(user ?? UserA, date ?? March1);

    /// <summary>A valid entry: by default 150 g of <see cref="GreekYoghurt"/> for user A on 2025-03-01.</summary>
    public static MealEntry AMealEntry(Food? food = null, decimal quantity = 150m, UserId? user = null, LogDate? date = null) =>
        MealEntry.Create(food ?? GreekYoghurt(), quantity, user ?? UserA, date ?? March1, CreatedAt);

    /// <summary>A log for user A on 2025-03-01 holding <paramref name="entries"/> in the given order.</summary>
    public static DailyLog LogWith(params MealEntry[] entries)
    {
        var log = EmptyLog();
        foreach (var entry in entries)
        {
            log.AddEntry(entry);
        }

        return log;
    }

    /// <summary>The AC3 correction: the same food (same FoodId) restated at 70 kcal per 100 g.</summary>
    public static Food CorrectedGreekYoghurt(Food original) =>
        original.WithCorrectedDetails("Greek yoghurt 0%", "g", 100m, new MacroNutrients(70m, 10.0m, 3.6m, 0.4m));

    /// <summary>
    /// Asserts that <paramref name="action"/> violates the rule identified by
    /// <paramref name="expectedCode"/>. Compares the code only, never the message, and names the
    /// expected code when nothing (or another exception) is thrown.
    /// </summary>
    public static DomainRuleViolationException AssertRuleViolation(string expectedCode, Action action)
    {
        var ex = Record.Exception(action);
        if (ex is not DomainRuleViolationException violation)
        {
            Assert.Fail($"Expected rule {expectedCode} to be violated, but {(ex is null ? "nothing was thrown" : ex.GetType().Name + " was thrown")}.");
            throw new UnreachableException();
        }

        Assert.Equal(expectedCode, violation.Code);
        return violation;
    }
}
