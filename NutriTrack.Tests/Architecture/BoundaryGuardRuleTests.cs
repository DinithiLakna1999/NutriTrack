using System.Text.RegularExpressions;
using System.Xml.Linq;
using static NutriTrack.Tests.Architecture.BoundaryGuardFixture;

namespace NutriTrack.Tests.Architecture;

/// <summary>
/// Story 62: each boundary rule in Directory.Build.targets rejects what it must, with the exact
/// message, one error per violating reference, and stops before compilation. The static tests at
/// the end pin the parts of the target a fixture run cannot see (hook points, allowed elements,
/// rule data that matches the real solution, and the design note's identifiers).
/// </summary>
/// <remarks>
/// Every failure test asserts the exact, complete list of messages, the exit code, and that the
/// build did not reach compilation. So a guard that is not hooked to PrepareForBuild, that reports
/// only some violations, that adds a summary error, or that lets the build carry on all fail here.
/// </remarks>
public class BoundaryGuardRuleTests
{
    private const string Domain = "NutriTrack.Domain";
    private const string Api = "NutriTrack.Api";
    private const string Worker = "NutriTrack.Worker";
    private const string Cli = "NutriTrack.Cli";
    private const string Postgres = "NutriTrack.Infrastructure.Postgres";
    private const string Cosmos = "NutriTrack.Infrastructure.Cosmos";
    private const string Redis = "NutriTrack.Infrastructure.Redis";

    private const string ValidateTarget = "_NutriTrackValidateBoundaries";

    private static readonly Regex NutriTrackIdentifier = new(@"\b_NutriTrack[A-Za-z]+\b", RegexOptions.CultureInvariant);

    [Fact]
    public void Guard_DomainReferencesApi_ReportsAc1Message()
    {
        AssertRejected(Domain, [ProjectRef(Api)], [DomainProjectViolation(Api)]);
    }

    [Fact]
    public void Guard_DomainReferencesAzureIdentity_ReportsPackageMessage()
    {
        AssertRejected(Domain, [PackageRef("Azure.Identity", "1.11.4")], [DomainPackageViolation("Azure.Identity")]);
    }

    [Fact]
    public void Guard_PostgresReferencesCosmos_ReportsInfrastructureMessage()
    {
        AssertRejected(Postgres, [ProjectRef(Domain), ProjectRef(Cosmos)], [InfrastructureViolation(Postgres, Cosmos)]);
    }

    [Fact]
    public void Guard_RedisReferencesApi_ReportsSingleError()
    {
        AssertRejected(Redis, [ProjectRef(Domain), ProjectRef(Api)], [InfrastructureViolation(Redis, Api)]);
    }

    [Theory]
    [InlineData(Worker, Api)]
    [InlineData(Api, Cli)]
    [InlineData(Cli, Worker)]
    public void Guard_EntryPointReferencesEntryPoint_ReportsEntryPointMessage(string project, string reference)
    {
        // Contribution: every entry in _NutriTrackEntryPoints is both a checked project and a forbidden reference.
        AssertRejected(project, [ProjectRef(Domain), ProjectRef(reference)], [EntryPointViolation(project, reference)]);
    }

    [Fact]
    public void Guard_DomainWithThreeReferences_ReportsThreeDistinctErrors()
    {
        // Catches reporting only the first violation, and any extra summary error.
        AssertRejected(
            Domain,
            [ProjectRef(Api), ProjectRef(Cli), PackageRef("Azure.Identity", "1.11.4")],
            [DomainPackageViolation("Azure.Identity"), DomainProjectViolation(Api), DomainProjectViolation(Cli)]);
    }

    [Theory]
    [InlineData(@"<ProjectReference Include=""..\nutritrack.cli\NUTRITRACK.CLI.csproj"" />", "NUTRITRACK.CLI")]
    [InlineData(@"<ProjectReference Include=""../NutriTrack.Cli/NutriTrack.Cli.csproj"" />", Cli)]
    [InlineData(@"<ProjectReference Include=""$(MSBuildThisFileDirectory)..\NutriTrack.Cli\NutriTrack.Cli.csproj"" />", Cli)]
    public void Guard_ReferencePathVariants_AreMatchedByFileNameIgnoringCase(string reference, string reportedAs)
    {
        // Mixed-case relative, forward-slash and absolute Includes all reduce to the file name.
        AssertRejected(Worker, [ProjectRef(Domain), reference], [EntryPointViolation(Worker, reportedAs)]);
    }

    [Fact]
    public void Guard_UnlistedInfrastructureProject_IsCoveredByPrefix()
    {
        // Reach: a library added in a later week is checked without editing the rule data.
        AssertRejected("NutriTrack.Infrastructure.KeyVault", [ProjectRef(Domain), ProjectRef(Cosmos)], [InfrastructureViolation("NutriTrack.Infrastructure.KeyVault", Cosmos)]);
    }

    [Fact]
    public void Guard_InfrastructureProjectEndingInTests_IsNotExempt()
    {
        // Over-reach: the NutriTrack.Tests exemption is an exact name, not a suffix or substring match.
        // (A pure prefix match on "NutriTrack.Tests" cannot over-reach onto a checked project: no rule
        // category shares that prefix, so there is no checked lookalike to test.)
        AssertRejected("NutriTrack.Infrastructure.Tests", [ProjectRef(Api)], [InfrastructureViolation("NutriTrack.Infrastructure.Tests", Api)]);
    }

    [Fact]
    public void Guard_Violation_IsReportedAgainstTheOffendingProjectFile()
    {
        using var fixture = new BoundaryGuardFixture();
        fixture.AddProject(Domain, ProjectRef(Api));
        var expectedSuffix = Path.Combine(Domain, Domain + ".csproj");

        var run = fixture.Build(Domain);

        // Compared by suffix: the temp root can be reported through a symlink (for example /private/var on macOS).
        Assert.Equal([DomainProjectViolation(Api)], run.Violations);
        Assert.Single(run.ErrorFiles);
        Assert.EndsWith(expectedSuffix, run.ErrorFiles[0], StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Directory.Build.targets", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void ValidateTarget_BeforeTargets_IncludeRestoreWalkAndPrepareForBuild()
    {
        var hooks = ((string?)ValidateTargetElement().Attribute("BeforeTargets") ?? string.Empty)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Assert.Equal(["_GenerateRestoreProjectPathWalk", "PrepareForBuild"], hooks);
    }

    [Fact]
    public void ValidateTarget_ChildElements_ArePropertyGroupItemGroupAndErrorOnly()
    {
        // NFR2: no Exec, no file I/O task, no inline task. An allow-list fails on any new task.
        var allowed = new[] { "PropertyGroup", "ItemGroup", "Error" };
        var targets = XDocument.Parse(EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.DirectoryBuildTargets));

        var children = ValidateTargetElement().Elements().Select(e => e.Name.LocalName).ToList();
        var targetNames = targets.Descendants().Where(e => e.Name.LocalName == "Target").Select(e => (string?)e.Attribute("Name")).ToList();

        Assert.Equal([ValidateTarget], targetNames);
        Assert.Contains("Error", children);
        Assert.Empty(children.Except(allowed));
        Assert.DoesNotContain(targets.Descendants(), e => e.Name.LocalName is "UsingTask" or "Import");
    }

    [Fact]
    public void RuleData_ListedProjects_ExistInTheSolution()
    {
        var solutionProjects = SolutionProjectNames();
        var listed = RuleItems("_NutriTrackNoReferences")
            .Concat(RuleItems("_NutriTrackEntryPoints"))
            .Concat(RuleItems("_NutriTrackExempt"))
            .ToList();

        Assert.Equal(5, listed.Count);
        Assert.Empty(listed.Except(solutionProjects));
    }

    [Fact]
    public void RuleData_InfrastructurePrefix_CoversEveryInfrastructureProjectInTheSolution()
    {
        var prefix = XDocument.Parse(EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.DirectoryBuildTargets))
            .Descendants().Single(e => e.Name.LocalName == "_NutriTrackInfrastructurePrefix").Value;

        var covered = SolutionProjectNames().Where(n => n.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList();

        Assert.Equal("NutriTrack.Infrastructure.", prefix);
        Assert.Equal([Cosmos, "NutriTrack.Infrastructure.Messaging", Postgres, Redis], covered.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void DesignNote_CitedIdentifiers_ExistInTargetsFile()
    {
        var targets = EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.DirectoryBuildTargets);
        var cited = NutriTrackIdentifier.Matches(EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.BoundariesNote))
            .Select(m => m.Value)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var missing = cited.Where(id => !NutriTrackIdentifier.Matches(targets).Any(m => m.Value == id)).ToList();

        // Reach: the note cites the switch, the target and every rule list, so the scan is not empty.
        Assert.Contains("_NutriTrackBoundaryCheckEnabled", cited);
        Assert.Contains(ValidateTarget, cited);
        Assert.Contains("_NutriTrackEntryPoints", cited);
        Assert.True(missing.Count == 0, "docs/architecture/modular-monolith-boundaries.md cites names that Directory.Build.targets does not define: " + string.Join(", ", missing));
    }

    [Theory]
    [InlineData("Use _NutriTrackEntryPoints here.", "_NutriTrackEntryPoints")]
    [InlineData("Set `-p:_NutriTrackBoundaryCheckEnabled=false`.", "_NutriTrackBoundaryCheckEnabled")]
    [InlineData("NutriTrack.Infrastructure.Postgres", null)]
    public void IdentifierMatcher_SampleText_FindsGuardIdentifiersOnly(string text, string? expected)
    {
        Assert.Equal(expected, NutriTrackIdentifier.Match(text) is { Success: true } m ? m.Value : null);
    }

    private static void AssertRejected(string project, string[] references, string[] expected)
    {
        using var fixture = new BoundaryGuardFixture();
        fixture.AddProject(project, references);

        var run = fixture.Build(project);

        Assert.True(run.ExitCode != 0, "Expected the build to fail:\n" + run.Output);
        Assert.Equal(expected.Order(StringComparer.Ordinal), run.SortedViolations);
        Assert.False(run.ReachedCompilation, "The build carried on past PrepareForBuild:\n" + run.Output);
    }

    private static XElement ValidateTargetElement() =>
        XDocument.Parse(EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.DirectoryBuildTargets))
            .Descendants()
            .Single(e => e.Name.LocalName == "Target" && (string?)e.Attribute("Name") == ValidateTarget);

    private static List<string> RuleItems(string itemName) =>
        XDocument.Parse(EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.DirectoryBuildTargets))
            .Descendants()
            .Where(e => e.Name.LocalName == itemName)
            .SelectMany(e => ((string?)e.Attribute("Include") ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToList();

    private static List<string> SolutionProjectNames() =>
        XDocument.Parse(EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.Solution))
            .Descendants()
            .Where(e => e.Name.LocalName == "Project")
            .Select(e => Path.GetFileNameWithoutExtension(((string?)e.Attribute("Path") ?? string.Empty).Replace('\\', '/')))
            .ToList();
}
