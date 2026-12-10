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
    public const string DomainModelNote = "Docs/domain-model.md";
    private const string DomainSourcePrefix = "DomainSource/";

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
}
