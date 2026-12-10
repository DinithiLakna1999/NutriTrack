using NutriTrack.Domain;
using NutriTrack.Domain.Common;
using static NutriTrack.Tests.Domain.TestData;

namespace NutriTrack.Tests.Domain;

public class MealEntryTests
{
    [Fact]
    public void Create_OneAndAHalfServings_ScalesSnapshotTo88Point5Kcal()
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
    public void Create_OneServing_SnapshotEqualsFoodValues()
    {
        var food = GreekYoghurt();

        var entry = MealEntry.Create(food, food.ServingSize, UserA, March1, CreatedAt);

        Assert.Equal(food.NutritionPerServing, entry.Nutrition);
    }

    [Fact]
    public void Create_FoodCorrectedTo70KcalAfterLogging_SnapshotAndTotalsUnchanged()
    {
        var food = GreekYoghurt();
        var entry = MealEntry.Create(food, 150m, UserA, March1, CreatedAt);
        var log = DailyLog.Create(UserA, March1);
        log.AddEntry(entry);
        var totalsBefore = log.Totals;

        // AC3: the same food, corrected to 70 kcal per 100 g. A snapshot re-derived from the
        // corrected food would give 105 kcal for 150 g, so this test fails if that ever happens.
        var corrected = CorrectedGreekYoghurt(food);

        Assert.Equal(food.Id, corrected.Id);
        Assert.Equal(70m, corrected.NutritionPerServing.Calories);
        Assert.Equal(new MacroNutrients(88.5m, 15m, 5.4m, 0.6m), entry.Nutrition);
        Assert.Equal("Greek yoghurt 0%", entry.DisplayName);
        Assert.Equal(totalsBefore, log.Totals);
        Assert.Equal(88.5m, log.Totals.Calories);
    }

    [Fact]
    public void Create_RecurringDecimalScale_SnapshotIsNotRounded()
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
    public void Create_NonPositiveQuantity_ThrowsMealQuantityNonPositive(decimal quantity)
    {
        AssertRuleViolation(
            DomainErrorCodes.MEAL_QUANTITY_NON_POSITIVE,
            () => MealEntry.Create(GreekYoghurt(), quantity, UserA, March1, CreatedAt));
    }

    [Fact]
    public void Create_EmptyUserId_ThrowsMealIdentityRequired()
    {
        AssertRuleViolation(
            DomainErrorCodes.MEAL_IDENTITY_REQUIRED,
            () => MealEntry.Create(GreekYoghurt(), 100m, default, March1, CreatedAt));
    }

    [Fact]
    public void Create_DefaultDate_ThrowsMealIdentityRequired()
    {
        AssertRuleViolation(
            DomainErrorCodes.MEAL_IDENTITY_REQUIRED,
            () => MealEntry.Create(GreekYoghurt(), 100m, UserA, default, CreatedAt));
    }

    [Fact]
    public void Create_EmptyUserAndZeroQuantity_ThrowsIdentityBeforeQuantity()
    {
        AssertRuleViolation(
            DomainErrorCodes.MEAL_IDENTITY_REQUIRED,
            () => MealEntry.Create(GreekYoghurt(), 0m, default, March1, CreatedAt));
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Create_NonUtcCreatedAt_ThrowsMealCreatedAtInvalid(DateTimeKind kind)
    {
        var createdAt = DateTime.SpecifyKind(CreatedAt, kind);

        AssertRuleViolation(
            DomainErrorCodes.MEAL_CREATED_AT_INVALID,
            () => MealEntry.Create(GreekYoghurt(), 100m, UserA, March1, createdAt));
    }

    [Fact]
    public void Create_DefaultCreatedAt_ThrowsMealCreatedAtInvalid()
    {
        AssertRuleViolation(
            DomainErrorCodes.MEAL_CREATED_AT_INVALID,
            () => MealEntry.Create(GreekYoghurt(), 100m, UserA, March1, default));
    }

    [Fact]
    public void Create_NullFood_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => MealEntry.Create(null!, 100m, UserA, March1, CreatedAt));
    }
}
