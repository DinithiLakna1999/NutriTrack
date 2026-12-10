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

    public static DomainRuleViolationException AssertRuleViolation(string expectedCode, Action action)
    {
        var ex = Assert.Throws<DomainRuleViolationException>(action);
        Assert.Equal(expectedCode, ex.Code);
        return ex;
    }
}
