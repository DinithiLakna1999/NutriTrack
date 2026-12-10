using NutriTrack.Domain;
using NutriTrack.Domain.Common;
using static NutriTrack.Tests.Domain.TestData;

namespace NutriTrack.Tests.Domain;

public class MealEntryTests
{
    [Fact]
    public void Create_scales_nutrition_to_the_quantity_and_copies_the_snapshot()
    {
        var food = GreekYoghurt();

        var entry = MealEntry.Create(food, 150m, UserA, March1, CreatedAt);

        Assert.Equal(88.5m, entry.Nutrition.Calories);
        Assert.Equal(15m, entry.Nutrition.Protein);
        Assert.Equal(5.4m, entry.Nutrition.Carbs);
        Assert.Equal(0.6m, entry.Nutrition.Fat);
        Assert.Equal(food.Id, entry.FoodId);
        Assert.Equal("Greek yoghurt 0%", entry.DisplayName);
        Assert.Equal(food.ServingUnit, entry.ServingUnit);
        Assert.Equal(150m, entry.Quantity);
        Assert.Equal(UserA, entry.UserId);
        Assert.Equal(March1, entry.Date);
        Assert.Equal(CreatedAt, entry.CreatedAtUtc);
        Assert.False(entry.Id.IsEmpty);
    }

    [Fact]
    public void Snapshot_at_one_serving_equals_the_food_values_at_creation()
    {
        var food = GreekYoghurt();

        var entry = MealEntry.Create(food, food.ServingSize, UserA, March1, CreatedAt);

        Assert.Equal(food.NutritionPerServing, entry.Nutrition);
    }

    [Fact]
    public void Correcting_the_food_later_changes_neither_the_entry_nor_the_daily_totals()
    {
        var food = GreekYoghurt();
        var entry = MealEntry.Create(food, 150m, UserA, March1, CreatedAt);
        var log = DailyLog.Create(UserA, March1);
        log.AddEntry(entry);
        var totalsBefore = log.Totals;

        var corrected = food.WithCorrectedDetails("Greek yoghurt 2%", "g", 100m, new MacroNutrients(80m, 9m, 4m, 2m));

        Assert.Equal(food.Id, corrected.Id);
        Assert.Equal(new MacroNutrients(88.5m, 15m, 5.4m, 0.6m), entry.Nutrition);
        Assert.Equal("Greek yoghurt 0%", entry.DisplayName);
        Assert.Equal(totalsBefore, log.Totals);
        Assert.Equal(88.5m, log.Totals.Calories);
    }

    [Fact]
    public void Snapshot_is_not_rounded()
    {
        var food = Food.Create("Bar", "portion", 3m, new MacroNutrients(100m, 10m, 0m, 0m));

        var entry = MealEntry.Create(food, 1m, UserA, March1, CreatedAt);

        // 100 / 3 at full decimal precision; rounding to 2 dp would give 33.33.
        Assert.Equal(100m * (1m / 3m), entry.Nutrition.Calories);
        Assert.NotEqual(33.33m, entry.Nutrition.Calories);
        Assert.True(entry.Nutrition.Calories.Scale > 2);
    }

    public static TheoryData<decimal> NonPositiveQuantities => new() { 0m, -1m, -0.001m };

    [Theory]
    [MemberData(nameof(NonPositiveQuantities))]
    public void Create_rejects_non_positive_quantity(decimal quantity)
    {
        AssertRuleViolation(
            DomainErrorCodes.MEAL_QUANTITY_NON_POSITIVE,
            () => MealEntry.Create(GreekYoghurt(), quantity, UserA, March1, CreatedAt));
    }

    [Fact]
    public void Create_rejects_empty_user_id()
    {
        AssertRuleViolation(
            DomainErrorCodes.MEAL_IDENTITY_REQUIRED,
            () => MealEntry.Create(GreekYoghurt(), 100m, default, March1, CreatedAt));
    }

    [Fact]
    public void Create_rejects_default_date()
    {
        AssertRuleViolation(
            DomainErrorCodes.MEAL_IDENTITY_REQUIRED,
            () => MealEntry.Create(GreekYoghurt(), 100m, UserA, default, CreatedAt));
    }

    [Fact]
    public void Create_checks_identity_before_quantity()
    {
        AssertRuleViolation(
            DomainErrorCodes.MEAL_IDENTITY_REQUIRED,
            () => MealEntry.Create(GreekYoghurt(), 0m, default, March1, CreatedAt));
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Create_rejects_non_utc_created_at(DateTimeKind kind)
    {
        var createdAt = DateTime.SpecifyKind(CreatedAt, kind);

        AssertRuleViolation(
            DomainErrorCodes.MEAL_CREATED_AT_INVALID,
            () => MealEntry.Create(GreekYoghurt(), 100m, UserA, March1, createdAt));
    }

    [Fact]
    public void Create_rejects_default_created_at()
    {
        AssertRuleViolation(
            DomainErrorCodes.MEAL_CREATED_AT_INVALID,
            () => MealEntry.Create(GreekYoghurt(), 100m, UserA, March1, default));
    }

    [Fact]
    public void Create_rejects_null_food_as_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => MealEntry.Create(null!, 100m, UserA, March1, CreatedAt));
    }
}
