using static NutriTrack.Tests.Architecture.BoundaryGuardFixture;

namespace NutriTrack.Tests.Architecture;

/// <summary>
/// Story 62: what the Directory.Build.targets boundary guard must let through (AC2, AC3), its
/// escape hatch (NFR5), the restore hook (AC1's cyclic example) and determinism (AC4).
/// </summary>
/// <remarks>
/// A passing build proves nothing on its own: a guard that never runs passes too. So every
/// "allowed" case is paired with a failing control run in the same test, and the allowed run must
/// reach compilation, which proves PrepareForBuild ran with the guard hooked to it.
/// </remarks>
public class BoundaryGuardBehaviourTests
{
    private const string Domain = "NutriTrack.Domain";
    private const string Api = "NutriTrack.Api";
    private const string Worker = "NutriTrack.Worker";
    private const string Cli = "NutriTrack.Cli";
    private const string Tests = "NutriTrack.Tests";
    private const string Postgres = "NutriTrack.Infrastructure.Postgres";
    private const string Cosmos = "NutriTrack.Infrastructure.Cosmos";
    private const string Redis = "NutriTrack.Infrastructure.Redis";
    private const string Messaging = "NutriTrack.Infrastructure.Messaging";

    private const string LookalikeTests = "NutriTrack.Infrastructure.Tests";

    private static readonly string[] AllProjects = [Domain, Api, Worker, Cli, Postgres, Cosmos, Redis, Messaging];

    public static TheoryData<string, string[], string, string[], string[]> CompliantGraphs => new()
    {
        // Project, allowed references | control project, control references, the control errors.
        { Domain, [], Domain, [ProjectRef(Api)], [DomainProjectViolation(Api)] },
        { Postgres, [@"<ProjectReference Include=""..\nutritrack.domain\NUTRITRACK.DOMAIN.csproj"" />"], Postgres, [ProjectRef(Domain), ProjectRef(Cosmos)], [InfrastructureViolation(Postgres, Cosmos)] },
        { Api, [ProjectRef(Domain), ProjectRef(Postgres), ProjectRef(Cosmos), ProjectRef(Redis), ProjectRef(Messaging)], Api, [ProjectRef(Domain), ProjectRef(Cli)], [EntryPointViolation(Api, Cli)] },
        { Worker, [ProjectRef(Domain), ProjectRef(Messaging), PackageRef("Microsoft.Extensions.Hosting", "10.0.15")], Worker, [ProjectRef(Domain), ProjectRef(Api)], [EntryPointViolation(Worker, Api)] },
        { Messaging, [ProjectRef(Domain), PackageRef("Azure.Messaging.ServiceBus")], Messaging, [ProjectRef(Domain), ProjectRef(Redis)], [InfrastructureViolation(Messaging, Redis)] },
        // The exemption: the same references fail for a project whose name only ends in ".Tests".
        { Tests, [.. AllProjects.Select(ProjectRef), PackageRef("xunit", "2.9.3")], LookalikeTests, [.. AllProjects.Select(ProjectRef), PackageRef("xunit", "2.9.3")], [.. AllProjects.Where(p => p != Domain).Select(p => InfrastructureViolation(LookalikeTests, p))] },
        // Prefix over-reach: "NutriTrack.InfrastructureTools" has no dot after Infrastructure, so it is unchecked.
        { "NutriTrack.InfrastructureTools", [ProjectRef(Cosmos)], "NutriTrack.Infrastructure.Tools", [ProjectRef(Cosmos)], [InfrastructureViolation("NutriTrack.Infrastructure.Tools", Cosmos)] },
        // Unknown projects are not checked by design (for example the future Functions project).
        { "NutriTrack.Functions", [ProjectRef(Api), ProjectRef(Cli)], Cli, [ProjectRef(Api)], [EntryPointViolation(Cli, Api)] },
    };

    [Theory]
    [MemberData(nameof(CompliantGraphs))]
    public void Guard_CompliantGraph_BuildsWhileControlFails(string project, string[] references, string controlProject, string[] controlReferences, string[] controlViolations)
    {
        using var fixture = new BoundaryGuardFixture();
        fixture.AddProject(project, references);
        var allowed = fixture.Build(project);

        using var controlFixture = new BoundaryGuardFixture();
        controlFixture.AddProject(controlProject, controlReferences);
        var control = controlFixture.Build(controlProject);

        AssertAllowed(allowed);
        AssertViolations(control, controlViolations);
    }

    [Fact]
    public void Guard_ImplicitlyDefinedPackage_IsIgnoredWhileExplicitPackageFails()
    {
        using var fixture = new BoundaryGuardFixture();
        fixture.AddProject(Domain, """<PackageReference Include="Sdk.Injected" Version="1.0.0" IsImplicitlyDefined="true" />""");
        var allowed = fixture.Build(Domain);

        using var controlFixture = new BoundaryGuardFixture();
        controlFixture.AddProject(Domain, PackageRef("Sdk.Injected"));
        var control = controlFixture.Build(Domain);

        AssertAllowed(allowed);
        AssertSingleViolation(control, DomainPackageViolation("Sdk.Injected"));
    }

    [Fact]
    public void Guard_DisableSwitch_SkipsCheckWhileDefaultRuns()
    {
        using var fixture = new BoundaryGuardFixture();
        fixture.AddProject(Postgres, ProjectRef(Domain), ProjectRef(Cosmos));

        var disabled = fixture.Build(Postgres, "_NutriTrackBoundaryCheckEnabled=false");
        var enabled = fixture.Build(Postgres);
        var explicitlyEnabled = fixture.Build(Postgres, "_NutriTrackBoundaryCheckEnabled=true");

        AssertAllowed(disabled);
        AssertSingleViolation(enabled, InfrastructureViolation(Postgres, Cosmos));
        AssertSingleViolation(explicitlyEnabled, InfrastructureViolation(Postgres, Cosmos));
    }

    [Fact]
    public void Restore_DomainApiCycle_ReportsBoundaryErrorInsteadOfMsb4006()
    {
        // AC1's own example is a cycle (the Api already references the Domain). NuGet restore rejects
        // a cycle with MSB4006 before PrepareForBuild, so only the restore hook can report it.
        using var fixture = new BoundaryGuardFixture();
        fixture.AddProject(Domain, ProjectRef(Api));
        fixture.AddProject(Api, ProjectRef(Domain));

        var run = fixture.Restore(Domain);

        Assert.True(run.ExitCode != 0, "Expected restore to fail:\n" + run.Output);
        Assert.Equal([DomainProjectViolation(Api)], run.Violations);
        Assert.DoesNotContain("MSB4006", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Guard_SameViolationsTwice_ReportsIdenticalOutput()
    {
        using var fixture = new BoundaryGuardFixture();
        fixture.AddProject(Domain, ProjectRef(Api), ProjectRef(Cli), PackageRef("Azure.Identity", "1.11.4"));

        var first = fixture.Build(Domain);
        var second = fixture.Build(Domain);

        Assert.Equal(3, first.Violations.Count);
        Assert.Equal(first.ExitCode, second.ExitCode);
        Assert.Equal(first.Violations, second.Violations);
    }

    private static void AssertAllowed(GuardRun run)
    {
        Assert.True(run.ExitCode == 0, "Expected the build to pass:\n" + run.Output);
        Assert.Empty(run.Violations);
        Assert.True(run.ReachedCompilation, "The build did not reach PrepareForBuild:\n" + run.Output);
    }

    private static void AssertSingleViolation(GuardRun run, string expected) => AssertViolations(run, [expected]);

    private static void AssertViolations(GuardRun run, string[] expected)
    {
        Assert.True(run.ExitCode != 0, "Expected the build to fail:\n" + run.Output);
        Assert.Equal(expected.Order(StringComparer.Ordinal), run.SortedViolations);
        Assert.False(run.ReachedCompilation, "The build carried on past PrepareForBuild:\n" + run.Output);
    }
}
