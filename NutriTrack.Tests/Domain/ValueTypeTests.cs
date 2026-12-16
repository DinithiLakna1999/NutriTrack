using NutriTrack.Domain.Common;
using static NutriTrack.Tests.Domain.TestData;

namespace NutriTrack.Tests.Domain;

public class ValueTypeTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void UserIdFrom_Blank_ThrowsUserIdRequired(string? value)
    {
        AssertRuleViolation(DomainErrorCodes.USER_ID_REQUIRED, () => UserId.From(value));
    }

    [Fact]
    public void UserIdFrom_PaddedValue_IsTrimmedAndComparedOrdinally()
    {
        var id = UserId.From("  abc  ");

        Assert.Equal("abc", id.Value);
        Assert.False(id.IsEmpty);
        Assert.Equal(UserId.From("abc"), id);
        Assert.NotEqual(UserId.From("ABC"), id);
        Assert.Equal(UserId.From("abc").GetHashCode(), id.GetHashCode());
    }

    [Fact]
    public void IsEmpty_DefaultValues_ReturnsTrue()
    {
        Assert.True(default(UserId).IsEmpty);
        Assert.Equal(string.Empty, default(UserId).Value);
        Assert.True(default(FoodId).IsEmpty);
        Assert.True(default(MealEntryId).IsEmpty);
        Assert.True(default(LogDate).IsEmpty);
        Assert.True(default(ServingUnit).IsEmpty);
        Assert.Equal(string.Empty, default(ServingUnit).Value);
    }

    [Fact]
    public void New_EntityIds_AreDistinctAndNotEmpty()
    {
        var a = FoodId.New();
        var b = FoodId.New();
        var c = MealEntryId.New();

        Assert.False(a.IsEmpty);
        Assert.False(c.IsEmpty);
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void EntityIdFrom_EmptyGuid_ThrowsEntityIdRequiredAndOthersRoundTrip()
    {
        AssertRuleViolation(DomainErrorCodes.ENTITY_ID_REQUIRED, () => FoodId.From(Guid.Empty));
        AssertRuleViolation(DomainErrorCodes.ENTITY_ID_REQUIRED, () => MealEntryId.From(Guid.Empty));

        var guid = Guid.NewGuid();
        Assert.Equal(guid, FoodId.From(guid).Value);
        Assert.Equal(MealEntryId.From(guid), MealEntryId.From(guid));
    }

    [Fact]
    public void LogDateFrom_DefaultDate_ThrowsLogDateRequiredAndOthersFormatIso()
    {
        AssertRuleViolation(DomainErrorCodes.LOG_DATE_REQUIRED, () => LogDate.From(default));

        var date = LogDate.From(new DateOnly(2025, 3, 1));
        Assert.Equal("2025-03-01", date.ToString());
        Assert.Equal(LogDate.From(new DateOnly(2025, 3, 1)), date);
        Assert.NotEqual(March2, date);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ServingUnitFrom_Blank_ThrowsFoodServingUnitRequired(string? value)
    {
        AssertRuleViolation(DomainErrorCodes.FOOD_SERVING_UNIT_REQUIRED, () => ServingUnit.From(value));
    }

    [Fact]
    public void ServingUnitFrom_PaddedValue_IsTrimmedAndKeepsCase()
    {
        Assert.Equal("mL", ServingUnit.From(" mL ").Value);
        Assert.NotEqual(ServingUnit.From("ml"), ServingUnit.From("mL"));
    }

    [Fact]
    public void MacroNutrients_AddAndScale_KeepFullPrecision()
    {
        var a = new MacroNutrients(1.1m, 2.2m, 3.3m, 4.4m);
        var b = new MacroNutrients(0.01m, 0.02m, 0.03m, 0.04m);

        Assert.Equal(new MacroNutrients(1.11m, 2.22m, 3.33m, 4.44m), a + b);
        Assert.Equal(new MacroNutrients(1.65m, 3.3m, 4.95m, 6.6m), a.Scale(1.5m));
        Assert.Equal(a, a + MacroNutrients.Zero);
        Assert.Equal(new MacroNutrients(0m, 0m, 0m, 0m), MacroNutrients.Zero);
    }

    public static TheoryData<decimal, decimal> AwayFromZeroCases => new()
    {
        // Each case differs from banker's rounding (MidpointRounding.ToEven).
        { 0.005m, 0.01m },
        { -0.005m, -0.01m },
        { 0.025m, 0.03m },
        { 12.345m, 12.35m },
    };

    [Theory]
    [MemberData(nameof(AwayFromZeroCases))]
    public void MacroNutrientsRound_Midpoint_RoundsHalfAwayFromZero(decimal input, decimal expected)
    {
        var rounded = new MacroNutrients(input, input, input, input).Round(2);

        Assert.Equal(new MacroNutrients(expected, expected, expected, expected), rounded);
    }
}
