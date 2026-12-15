using System.Reflection;

namespace NutriTrack.Tests.Architecture;

/// <summary>
/// Repository files embedded into the test assembly by NutriTrack.Tests.csproj, so the
/// architecture guards never read from disk at test time.
/// </summary>
internal static class EmbeddedRepositoryFiles
{
    public const string DomainProject = "DomainProject/NutriTrack.Domain.csproj";
    public const string DirectoryBuildProps = "Repository/Directory.Build.props";
    public const string DirectoryBuildTargets = "Repository/Directory.Build.targets";
    public const string GlobalJson = "Repository/global.json";
    public const string Solution = "Repository/NutriTrack.slnx";
    public const string DomainModelNote = "Docs/domain-model.md";
    public const string DomainTestMap = "Docs/domain-test-map.md";
    public const string BoundariesNote = "Docs/architecture/modular-monolith-boundaries.md";
    public const string RunnerConfig = "TestProject/xunit.runner.json";
    public const string CiWorkflow = "Repository/.github/workflows/ci.yml";
    public const string WebProxyConfig = "Web/proxy.conf.json";
    public const string ApiLaunchSettings = "ApiProject/Properties/launchSettings.json";
    public const string ApiProgram = "ApiProject/Program.cs";
    private const string DomainSourcePrefix = "DomainSource/";
    private const string TestSourcePrefix = "TestSource/";

    private static readonly Assembly Assembly = typeof(EmbeddedRepositoryFiles).Assembly;

    public static string Read(string logicalName)
    {
        using var stream = Assembly.GetManifestResourceStream(logicalName)
            ?? throw new InvalidOperationException($"Embedded resource '{logicalName}' is missing; check NutriTrack.Tests.csproj.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>Every embedded Domain source file, keyed by its path relative to the Domain project (forward slashes).</summary>
    public static IReadOnlyDictionary<string, string> DomainSources() =>
        Assembly.GetManifestResourceNames()
            .Where(name => name.Replace('\\', '/').StartsWith(DomainSourcePrefix, StringComparison.Ordinal))
            .ToDictionary(name => name.Replace('\\', '/')[DomainSourcePrefix.Length..], Read, StringComparer.Ordinal);

    /// <summary>Every embedded test source file, keyed by its path relative to the test project (forward slashes).</summary>
    public static IReadOnlyDictionary<string, string> TestSources() =>
        Assembly.GetManifestResourceNames()
            .Where(name => name.Replace('\\', '/').StartsWith(TestSourcePrefix, StringComparison.Ordinal))
            .ToDictionary(name => name.Replace('\\', '/')[TestSourcePrefix.Length..], Read, StringComparer.Ordinal);
}
