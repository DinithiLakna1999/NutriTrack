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
    /// <summary>A backticked <c>Class.Method</c> test citation in docs/domain-test-map.md; test classes end in "Tests".</summary>
    private static readonly Regex TestReference = new(
        @"`(?<class>[A-Z][A-Za-z0-9]*Tests)\.(?<method>[A-Za-z][A-Za-z0-9_]*)`",
        RegexOptions.CultureInvariant);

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
    public void DomainErrorCodes_Catalogue_HasFourteenUniqueUpperSnakeCodesEqualToNames()
    {
        var codes = DeclaredCodes();

        Assert.Equal(14, codes.Count);
        Assert.All(codes, c => Assert.Equal(c.Name, c.Value));
        Assert.All(codes, c => Assert.Matches(UpperSnake, c.Value));
        Assert.Equal(codes.Count, codes.Select(c => c.Value).Distinct(StringComparer.Ordinal).Count());
    }

    [Theory]
    [MemberData(nameof(AllCodes))]
    public void DomainModelNote_EachCode_IsListed(string code)
    {
        var note = EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.DomainModelNote);

        Assert.Contains($"`{code}`", note, StringComparison.Ordinal);
    }

    [Fact]
    public void DomainTestMap_EveryDomainErrorCode_HasRowCitingATest()
    {
        var rows = EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.DomainTestMap)
            .Split('\n')
            .Where(line => line.TrimStart().StartsWith('|'))
            .ToList();

        var missing = DeclaredCodes()
            .Select(c => c.Value)
            .Where(code => !rows.Any(row => row.Contains($"`{code}`", StringComparison.Ordinal) && TestReference.IsMatch(row)))
            .ToList();

        Assert.True(missing.Count == 0, "docs/domain-test-map.md needs a row citing a Class.Method test for: " + string.Join(", ", missing));
    }

    [Fact]
    public void DomainTestMap_EveryReferencedTest_ExistsInTheSuite()
    {
        var references = TestReference.Matches(EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.DomainTestMap))
            .Select(m => (Class: m.Groups["class"].Value, Method: m.Groups["method"].Value))
            .ToList();
        var testClasses = typeof(DomainErrorCodesTests).Assembly.GetTypes().ToLookup(t => t.Name, StringComparer.Ordinal);

        var unresolved = references
            .Where(r => !testClasses[r.Class].Any(t => t.GetMethod(r.Method)?.IsDefined(typeof(FactAttribute), inherit: true) == true))
            .Select(r => $"{r.Class}.{r.Method}")
            .Distinct(StringComparer.Ordinal)
            .ToList();

        Assert.True(references.Count >= 14, $"Expected at least one test reference per code in docs/domain-test-map.md, found {references.Count}.");
        Assert.True(unresolved.Count == 0, "docs/domain-test-map.md cites tests that do not exist: " + string.Join(", ", unresolved));
    }

    [Fact]
    public void Triggers_DeclaredCodes_MatchOneToOne()
    {
        var declared = DeclaredCodes().Select(c => c.Value).ToHashSet(StringComparer.Ordinal);

        Assert.True(declared.SetEquals(Triggers.Keys), "Each DomainErrorCodes constant needs exactly one trigger in this test.");
    }

    [Theory]
    [MemberData(nameof(AllCodes))]
    public void DomainErrorCodes_EachCode_IsThrownByItsRule(string code)
    {
        AssertRuleViolation(code, Triggers[code]);
    }

    internal static List<(string Name, string Value)> DeclaredCodes() =>
        typeof(DomainErrorCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (f.Name, Value: (string)f.GetRawConstantValue()!))
            .ToList();
}
