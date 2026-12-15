using System.Diagnostics;

namespace NutriTrack.Tests.Architecture;

/// <summary>
/// A throwaway directory that runs the real Directory.Build.targets boundary guard (Story 62)
/// against generated SDK-style projects, through <c>dotnet msbuild</c> in a child process.
/// </summary>
/// <remarks>
/// The guard is MSBuild, so it is tested as MSBuild: no Microsoft.Build package is added. The
/// directory holds the embedded Directory.Build.targets and global.json, plus an empty
/// Directory.Build.props that stops MSBuild from importing anything above it. Each fixture
/// project gets a probe target that depends on PrepareForBuild: the probe message appears only
/// when the build carried on past the point where compilation would start. Every test creates
/// its own fixture, so tests share no state and can run in parallel.
/// </remarks>
internal sealed class BoundaryGuardFixture : IDisposable
{
    public const string ProbeTarget = "NutriTrackFixtureProbe";
    public const string ProbeMessage = "NUTRITRACK-FIXTURE-PROBE-REACHED";
    public const string ViolationPrefix = "NutriTrack boundary violation: ";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    private static readonly string[] InheritedMSBuildVariables = ["MSBUILD_EXE_PATH", "MSBuildSDKsPath", "MSBuildExtensionsPath"];

    public BoundaryGuardFixture()
    {
        Root = Directory.CreateTempSubdirectory("nt-boundary-").FullName;
        File.WriteAllText(Path.Combine(Root, "Directory.Build.targets"), EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.DirectoryBuildTargets));
        File.WriteAllText(Path.Combine(Root, "global.json"), EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.GlobalJson));
        File.WriteAllText(Path.Combine(Root, "Directory.Build.props"), "<Project />\n");
    }

    public string Root { get; }

    /// <summary>A ProjectReference written the way the real projects write it: <c>..\Name\Name.csproj</c>.</summary>
    public static string ProjectRef(string name) => $"""<ProjectReference Include="..\{name}\{name}.csproj" />""";

    public static string PackageRef(string id, string version = "1.0.0") => $"""<PackageReference Include="{id}" Version="{version}" />""";

    /// <summary>The message the guard reports for a Domain project reference (AC1 example).</summary>
    public static string DomainProjectViolation(string reference) =>
        $"{ViolationPrefix}NutriTrack.Domain must not reference project '{reference}'. Remove the ProjectReference.";

    public static string DomainPackageViolation(string package) =>
        $"{ViolationPrefix}NutriTrack.Domain must not reference package '{package}'. Remove the PackageReference.";

    public static string InfrastructureViolation(string project, string reference) =>
        $"{ViolationPrefix}{project} must not reference project '{reference}'. Infrastructure libraries may reference NutriTrack.Domain only.";

    public static string EntryPointViolation(string project, string reference) =>
        $"{ViolationPrefix}{project} must not reference project '{reference}'. Entry points (NutriTrack.Api, NutriTrack.Worker, NutriTrack.Cli) must not reference each other.";

    /// <summary>Writes <c>Root/name/name.csproj</c> with the given reference items and returns its full path.</summary>
    public string AddProject(string name, params string[] referenceItems)
    {
        var directory = Directory.CreateDirectory(Path.Combine(Root, name)).FullName;
        var path = Path.Combine(directory, name + ".csproj");
        File.WriteAllText(path, $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                {string.Join("\n    ", referenceItems)}
              </ItemGroup>
              <Target Name="{ProbeTarget}" DependsOnTargets="PrepareForBuild">
                <Message Importance="high" Text="{ProbeMessage}" />
              </Target>
            </Project>

            """);
        return path;
    }

    /// <summary>Runs the probe target (which depends on PrepareForBuild) for one fixture project.</summary>
    public GuardRun Build(string projectName, params string[] properties) => Run(projectName, ProbeTarget, properties);

    /// <summary>Runs NuGet restore for one fixture project; the guard also hooks the restore graph walk.</summary>
    public GuardRun Restore(string projectName, params string[] properties) => Run(projectName, "Restore", properties);

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // A lingering child process can hold a file briefly; the OS temp cleanup removes the rest.
        }
    }

    private GuardRun Run(string projectName, string target, string[] properties)
    {
        var start = new ProcessStartInfo(DotnetHost())
        {
            WorkingDirectory = Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in new[] { "msbuild", Path.Combine(Root, projectName, projectName + ".csproj"), $"-t:{target}", "-nologo", "-v:m", "-tl:off", "-clp:NoSummary", "-nodeReuse:false" })
        {
            start.ArgumentList.Add(argument);
        }
        foreach (var property in properties)
        {
            start.ArgumentList.Add($"-p:{property}");
        }
        foreach (var variable in InheritedMSBuildVariables)
        {
            start.Environment.Remove(variable);
        }
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_NOLOGO"] = "1";

        using var process = Process.Start(start) ?? throw new InvalidOperationException("dotnet msbuild did not start.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(Timeout))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"dotnet msbuild {projectName} -t:{target} did not finish within {Timeout.TotalSeconds} s.");
        }
        process.WaitForExit();

        return GuardRun.Parse(process.ExitCode, stdout.Result + stderr.Result);
    }

    private static string DotnetHost() =>
        Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") is { Length: > 0 } host && File.Exists(host) ? host : "dotnet";
}

/// <summary>The outcome of one guard run: exit code, boundary messages in output order, and the raw log.</summary>
internal sealed record GuardRun(int ExitCode, IReadOnlyList<string> Violations, IReadOnlyList<string> ErrorFiles, string Output)
{
    private const string ErrorMarker = " : error : ";

    public bool ReachedCompilation => Output.Contains(BoundaryGuardFixture.ProbeMessage, StringComparison.Ordinal);

    /// <summary>The violations sorted ordinally, for exact comparison with an expected set.</summary>
    public IReadOnlyList<string> SortedViolations => Violations.Order(StringComparer.Ordinal).ToList();

    public static GuardRun Parse(int exitCode, string output)
    {
        var lines = output.Split('\n').Select(l => l.TrimEnd('\r').Trim()).ToList();
        var violations = new List<string>();
        var files = new List<string>();
        foreach (var line in lines)
        {
            var start = line.IndexOf(BoundaryGuardFixture.ViolationPrefix, StringComparison.Ordinal);
            if (start < 0)
            {
                continue;
            }
            var end = line.LastIndexOf(" [", StringComparison.Ordinal);
            violations.Add(end > start ? line[start..end] : line[start..]);
            var marker = line.IndexOf(ErrorMarker, StringComparison.Ordinal);
            files.Add(marker > 0 ? line[..marker] : string.Empty);
        }
        return new GuardRun(exitCode, violations, files, output);
    }
}
