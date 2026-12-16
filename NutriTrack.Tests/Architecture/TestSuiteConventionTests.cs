using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using NutriTrack.Domain.Common;
using NutriTrack.Tests.Domain;

namespace NutriTrack.Tests.Architecture;

/// <summary>
/// Story 61 conventions for the suite itself, checked on every run:
/// test names follow <c>Method_Scenario_ExpectedBehaviour</c> (NFR3); tests name error codes only
/// through <see cref="DomainErrorCodes"/> constants and never read exception messages (AC7);
/// the runner never stops on the first failure (AC9 / NFR6).
/// </summary>
/// <remarks>
/// This file is the single exemption from the message scan, because it has to spell the pattern
/// it looks for. It never spells a code value as a literal either: samples are built at run time.
/// </remarks>
public class TestSuiteConventionTests
{
    private const string ThisFile = "Architecture/TestSuiteConventionTests.cs";

    private static readonly Regex MethodScenarioExpectedBehaviour = new(
        "^[A-Z][A-Za-z0-9]*_[A-Z][A-Za-z0-9]*_[A-Z][A-Za-z0-9]*$",
        RegexOptions.CultureInvariant);

    private static readonly Regex MessageRead = new(@"\.Message\b", RegexOptions.CultureInvariant);

    /// <summary>Names kept on purpose. ADR-P1 (meal-entry-stores-a-nutrition-snapshot-not-a-food-reference) cites this test by name.</summary>
    private static readonly string[] NamingExemptions = [nameof(ImmutabilityTests.MealEntry_holds_no_reference_to_Food)];

    private static readonly string[] MessageScanExemptions = [ThisFile];

    [Fact]
    public void TestMethods_AllNames_FollowMethodScenarioExpectedBehaviour()
    {
        var names = TestMethodNames();

        var offending = names.Where(n => !NamingExemptions.Contains(n) && !MethodScenarioExpectedBehaviour.IsMatch(n)).ToList();

        // Reach: the population is the real suite, not an empty or partial scan.
        Assert.Contains(nameof(FoodTests.Create_BlankName_ThrowsFoodNameRequired), names);
        Assert.True(names.Count >= 80, $"Expected the whole suite in the naming scan, found {names.Count} test methods.");

        // Over-reach and contribution: exactly one exemption, and it names a real test.
        Assert.Single(NamingExemptions);
        Assert.Contains(NamingExemptions[0], names);

        Assert.True(offending.Count == 0, "Test names must follow Method_Scenario_ExpectedBehaviour: " + string.Join(", ", offending));
    }

    [Theory]
    [InlineData("Create_BlankName_ThrowsFoodNameRequired", true)]
    [InlineData("Totals_TenEntriesOfHalfACent_RoundsSumOnceTo005", true)]
    [InlineData("Create_rejects_blank_name", false)]
    [InlineData("CreateRejectsBlankName", false)]
    [InlineData("Create_BlankName", false)]
    [InlineData("Create_BlankName_Throws_FoodNameRequired", false)]
    [InlineData("create_BlankName_Throws", false)]
    public void NamingRule_SampleNames_AcceptsCompliantAndRejectsSentences(string name, bool compliant)
    {
        Assert.Equal(compliant, MethodScenarioExpectedBehaviour.IsMatch(name));
    }

    [Fact]
    public void TestSources_ErrorCodeValues_AppearOnlyViaDomainErrorCodesConstants()
    {
        var codes = DomainErrorCodesTests.DeclaredCodes().Select(c => c.Value).ToList();

        var offending = EmbeddedRepositoryFiles.TestSources()
            .SelectMany(file => CodeLiteralsIn(file.Value, codes).Select(code => $"{file.Key}: {code}"))
            .ToList();

        Assert.NotEmpty(codes);
        Assert.True(offending.Count == 0, "Use DomainErrorCodes constants, not string literals: " + string.Join(", ", offending));
    }

    [Fact]
    public void TestSources_ExceptionMessage_IsNeverRead()
    {
        var sources = EmbeddedRepositoryFiles.TestSources();

        var offending = sources
            .Where(file => !MessageScanExemptions.Contains(file.Key))
            .SelectMany(file => file.Value.Split('\n').Select((line, i) => (file.Key, Line: i + 1, Text: line)))
            .Where(l => MessageRead.IsMatch(l.Text))
            .Select(l => $"{l.Key}:{l.Line}: {l.Text.Trim()}")
            .ToList();

        // Over-reach and contribution: exactly one exempt file, and it is in the scanned set.
        Assert.Single(MessageScanExemptions);
        Assert.Contains(ThisFile, sources.Keys);

        Assert.True(offending.Count == 0, "Assert DomainRuleViolationException.Code, never the message: " + string.Join(", ", offending));
    }

    [Fact]
    public void TestSources_Scan_ReachesTestFilesOnly()
    {
        var files = EmbeddedRepositoryFiles.TestSources().Keys.ToList();

        Assert.Contains("Domain/FoodTests.cs", files);
        Assert.Contains("Domain/DailyTotalsTests.cs", files);
        Assert.Contains("Domain/TestData.cs", files);
        Assert.Contains(ThisFile, files);
        Assert.DoesNotContain(files, f => f.StartsWith("obj/", StringComparison.Ordinal) || f.StartsWith("bin/", StringComparison.Ordinal));
    }

    [Fact]
    public void SourceDetectors_SampleLines_FlagLiteralsAndMessageOnly()
    {
        var code = DomainErrorCodes.FOOD_NAME_REQUIRED;
        var quoted = "\"" + code + "\"";
        string[] codes = [code];

        Assert.Equal([code], CodeLiteralsIn($"AssertRuleViolation({quoted}, act);", codes));
        Assert.Empty(CodeLiteralsIn("AssertRuleViolation(DomainErrorCodes." + code + ", act);", codes));
        Assert.Matches(MessageRead, "Assert.Equal(expected, ex" + ".Message);");
        Assert.DoesNotMatch(MessageRead, "Assert.Equal(expected, ex.Code); // MessageText");
        Assert.DoesNotMatch(MessageRead, "var x = ex.MessageId;");
    }

    [Fact]
    public void RunnerConfig_FailFast_IsDisabledAndCollectionsParallel()
    {
        using var config = JsonDocument.Parse(EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.RunnerConfig));
        var root = config.RootElement;

        Assert.True(root.TryGetProperty("stopOnFail", out var stopOnFail), "xunit.runner.json must set stopOnFail explicitly.");
        Assert.False(stopOnFail.GetBoolean(), "stopOnFail must be false so one run reports every failing test.");
        Assert.True(root.TryGetProperty("parallelizeTestCollections", out var parallel), "xunit.runner.json must set parallelizeTestCollections explicitly.");
        Assert.True(parallel.GetBoolean(), "parallelizeTestCollections must be true (NFR6).");
    }

    private static List<string> TestMethodNames() =>
        typeof(TestSuiteConventionTests).Assembly.GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(m => m.IsDefined(typeof(FactAttribute), inherit: true))
            .Select(m => m.Name)
            .ToList();

    private static List<string> CodeLiteralsIn(string source, IEnumerable<string> codes) =>
        codes.Where(code => source.Contains("\"" + code + "\"", StringComparison.Ordinal)).ToList();
}
