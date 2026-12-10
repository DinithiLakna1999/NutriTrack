using System.Reflection;
using System.Text.RegularExpressions;
using NutriTrack.Domain;
using NutriTrack.Domain.Common;
using static NutriTrack.Tests.Domain.TestData;

namespace NutriTrack.Tests.Architecture;

/// <summary>
/// NFR5: every rule has a unique, documented code, and every code in the catalogue is actually
/// thrown by the rule it names.
/// </summary>
public class DomainErrorCodesTests
{
    private static readonly Regex UpperSnake = new("^[A-Z][A-Z0-9]*(_[A-Z0-9]+)*$", RegexOptions.CultureInvariant);

    private static readonly IReadOnlyDictionary<string, Action> Triggers = new Dictionary<string, Action>
    {
        [DomainErrorCodes.FOOD_NAME_REQUIRED] = () => Food.Create(" ", "g", 100m, GreekYoghurtNutrition),
        [DomainErrorCodes.FOOD_SERVING_UNIT_REQUIRED] = () => Food.Create("Oats", " ", 100m, GreekYoghurtNutrition),
        [DomainErrorCodes.FOOD_SERVING_SIZE_INVALID] = () => Food.Create("Oats", "g", 0m, GreekYoghurtNutrition),
        [DomainErrorCodes.FOOD_NUTRITION_INVALID] = () => Food.Create("Oats", "g", 100m, new MacroNutrients(0m, 0m, 0m, 0m)),
        [DomainErrorCodes.MEAL_QUANTITY_NON_POSITIVE] = () => MealEntry.Create(GreekYoghurt(), 0m, UserA, March1, CreatedAt),
        [DomainErrorCodes.MEAL_IDENTITY_REQUIRED] = () => MealEntry.Create(GreekYoghurt(), 1m, default, March1, CreatedAt),
        [DomainErrorCodes.MEAL_CREATED_AT_INVALID] = () => MealEntry.Create(GreekYoghurt(), 1m, UserA, March1, DateTime.SpecifyKind(CreatedAt, DateTimeKind.Local)),
        [DomainErrorCodes.DAILYLOG_IDENTITY_REQUIRED] = () => DailyLog.Create(UserA, default),
        [DomainErrorCodes.DAILYLOG_USER_MISMATCH] = () => DailyLog.Create(UserA, March1).AddEntry(EntryWith(GreekYoghurtNutrition, UserB, March1)),
        [DomainErrorCodes.DAILYLOG_DATE_MISMATCH] = () => DailyLog.Create(UserA, March1).AddEntry(EntryWith(GreekYoghurtNutrition, UserA, March2)),
        [DomainErrorCodes.DAILYLOG_DUPLICATE_ENTRY] = () =>
        {
            var log = DailyLog.Create(UserA, March1);
            var entry = EntryWithCalories(1m);
            log.AddEntry(entry);
            log.AddEntry(entry);
        },
        [DomainErrorCodes.USER_ID_REQUIRED] = () => UserId.From(""),
        [DomainErrorCodes.ENTITY_ID_REQUIRED] = () => FoodId.From(Guid.Empty),
        [DomainErrorCodes.LOG_DATE_REQUIRED] = () => LogDate.From(default),
    };

    public static TheoryData<string> AllCodes()
    {
        var data = new TheoryData<string>();
        foreach (var code in DeclaredCodes())
        {
            data.Add(code.Value);
        }

        return data;
    }

    [Fact]
    public void Catalogue_is_not_empty_and_values_are_unique_upper_snake_and_equal_to_their_names()
    {
        var codes = DeclaredCodes();

        Assert.Equal(14, codes.Count);
        Assert.All(codes, c => Assert.Equal(c.Name, c.Value));
        Assert.All(codes, c => Assert.Matches(UpperSnake, c.Value));
        Assert.Equal(codes.Count, codes.Select(c => c.Value).Distinct(StringComparer.Ordinal).Count());
    }

    [Theory]
    [MemberData(nameof(AllCodes))]
    public void Every_code_is_listed_in_the_design_note(string code)
    {
        var note = EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.DomainModelNote);

        Assert.Contains($"`{code}`", note, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_code_has_a_trigger_and_every_trigger_is_a_declared_code()
    {
        var declared = DeclaredCodes().Select(c => c.Value).ToHashSet(StringComparer.Ordinal);

        Assert.True(declared.SetEquals(Triggers.Keys), "Each DomainErrorCodes constant needs exactly one trigger in this test.");
    }

    [Theory]
    [MemberData(nameof(AllCodes))]
    public void Every_code_is_thrown_by_its_rule(string code)
    {
        AssertRuleViolation(code, Triggers[code]);
    }

    private static List<(string Name, string Value)> DeclaredCodes() =>
        typeof(DomainErrorCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (f.Name, Value: (string)f.GetRawConstantValue()!))
            .ToList();
}
