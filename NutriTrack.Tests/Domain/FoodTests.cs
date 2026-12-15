using NutriTrack.Domain;
using NutriTrack.Domain.Common;
using static NutriTrack.Tests.Domain.TestData;

namespace NutriTrack.Tests.Domain;

public class FoodTests
{
    [Fact]
    public void Create_ValidValues_AssignsIdAndKeepsEveryValue()
    {
        var food = Food.Create("Greek yoghurt 0%", "g", 100m, new MacroNutrients(59m, 10.0m, 3.6m, 0.4m));

        Assert.False(food.Id.IsEmpty);
        Assert.Equal("Greek yoghurt 0%", food.Name);
        Assert.Equal("g", food.ServingUnit.Value);
        Assert.Equal(100m, food.ServingSize);
        Assert.Equal(59m, food.NutritionPerServing.Calories);
        Assert.Equal(10.0m, food.NutritionPerServing.Protein);
        Assert.Equal(3.6m, food.NutritionPerServing.Carbs);
        Assert.Equal(0.4m, food.NutritionPerServing.Fat);
    }

    [Fact]
    public void Create_PaddedNameAndUnit_TrimsThemAndMintsDistinctIds()
    {
        var food = Food.Create("  Oats  ", " g ", 40m, GreekYoghurtNutrition);

        Assert.Equal("Oats", food.Name);
        Assert.Equal("g", food.ServingUnit.Value);
        Assert.NotEqual(GreekYoghurt().Id, GreekYoghurt().Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankName_ThrowsFoodNameRequired(string? name)
    {
        AssertRuleViolation(DomainErrorCodes.FOOD_NAME_REQUIRED, () => Food.Create(name, "g", 100m, GreekYoghurtNutrition));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void Create_BlankServingUnit_ThrowsFoodServingUnitRequired(string? unit)
    {
        AssertRuleViolation(DomainErrorCodes.FOOD_SERVING_UNIT_REQUIRED, () => Food.Create("Oats", unit, 100m, GreekYoghurtNutrition));
    }

    public static TheoryData<decimal> InvalidServingSizes => new() { 0m, -1m, -0.0001m };

    [Theory]
    [MemberData(nameof(InvalidServingSizes))]
    public void Create_NonPositiveServingSize_ThrowsFoodServingSizeInvalid(decimal size)
    {
        AssertRuleViolation(DomainErrorCodes.FOOD_SERVING_SIZE_INVALID, () => Food.Create("Oats", "g", size, GreekYoghurtNutrition));
    }

    public static TheoryData<MacroNutrients> InvalidNutrition => new()
    {
        new MacroNutrients(0m, 1m, 1m, 1m),
        new MacroNutrients(-1m, 1m, 1m, 1m),
        new MacroNutrients(9000.01m, 1m, 1m, 1m),
        new MacroNutrients(9001m, 1m, 1m, 1m),
        new MacroNutrients(100m, -0.1m, 1m, 1m),
        new MacroNutrients(100m, 1m, -0.1m, 1m),
        new MacroNutrients(100m, 1m, 1m, -0.1m),
    };

    [Theory]
    [MemberData(nameof(InvalidNutrition))]
    public void Create_InvalidNutrition_ThrowsFoodNutritionInvalid(MacroNutrients nutrition)
    {
        AssertRuleViolation(DomainErrorCodes.FOOD_NUTRITION_INVALID, () => Food.Create("Oats", "g", 100m, nutrition));
    }

    [Fact]
    public void Create_CaloriesAtUpperBoundWithZeroMacros_IsAccepted()
    {
        Assert.Equal(9000m, Food.MaxCaloriesPerServing);

        var food = Food.Create("Oil drum", "portion", 1m, new MacroNutrients(Food.MaxCaloriesPerServing, 0m, 0m, 0m));

        Assert.Equal(9000m, food.NutritionPerServing.Calories);
        Assert.Equal(0m, food.NutritionPerServing.Protein);
    }

    [Fact]
    public void Create_CaloriesJustAboveZero_IsAccepted()
    {
        // Lower boundary of FOOD_NUTRITION_INVALID: calories must be > 0, so the smallest
        // 2 dp value is accepted while 0 (see InvalidNutrition) is rejected.
        var food = Food.Create("Sugar-free mint", "piece", 1m, new MacroNutrients(0.01m, 0m, 0m, 0m));

        Assert.Equal(0.01m, food.NutritionPerServing.Calories);
    }

    [Fact]
    public void Create_SeveralInvalidInputs_ReportsFirstRuleInDocumentedOrder()
    {
        // Every input is invalid: the name rule is checked first.
        AssertRuleViolation(DomainErrorCodes.FOOD_NAME_REQUIRED, () => Food.Create(" ", " ", 0m, default));
        AssertRuleViolation(DomainErrorCodes.FOOD_SERVING_UNIT_REQUIRED, () => Food.Create("Oats", " ", 0m, default));
        AssertRuleViolation(DomainErrorCodes.FOOD_SERVING_SIZE_INVALID, () => Food.Create("Oats", "g", 0m, default));
    }

    [Fact]
    public void WithCorrectedDetails_ValidValues_KeepsIdAndLeavesOriginalUnchanged()
    {
        var original = GreekYoghurt();

        var corrected = original.WithCorrectedDetails(" Greek yoghurt ", "g", 150m, new MacroNutrients(80m, 12m, 4m, 0.5m));

        Assert.Equal(original.Id, corrected.Id);
        Assert.NotSame(original, corrected);
        Assert.Equal("Greek yoghurt", corrected.Name);
        Assert.Equal(150m, corrected.ServingSize);
        Assert.Equal(80m, corrected.NutritionPerServing.Calories);
        Assert.Equal("Greek yoghurt 0%", original.Name);
        Assert.Equal(100m, original.ServingSize);
        Assert.Equal(GreekYoghurtNutrition, original.NutritionPerServing);
    }

    [Fact]
    public void WithCorrectedDetails_InvalidValues_ThrowsSameCodesAsCreate()
    {
        var food = GreekYoghurt();

        AssertRuleViolation(DomainErrorCodes.FOOD_NAME_REQUIRED, () => food.WithCorrectedDetails("", "g", 100m, GreekYoghurtNutrition));
        AssertRuleViolation(DomainErrorCodes.FOOD_SERVING_UNIT_REQUIRED, () => food.WithCorrectedDetails("Oats", null, 100m, GreekYoghurtNutrition));
        AssertRuleViolation(DomainErrorCodes.FOOD_SERVING_SIZE_INVALID, () => food.WithCorrectedDetails("Oats", "g", -5m, GreekYoghurtNutrition));
        AssertRuleViolation(DomainErrorCodes.FOOD_NUTRITION_INVALID, () => food.WithCorrectedDetails("Oats", "g", 100m, new MacroNutrients(9001m, 0m, 0m, 0m)));
    }
}
