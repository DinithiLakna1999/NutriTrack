using System.Text.RegularExpressions;
using System.Xml.Linq;
using NutriTrack.Domain;

namespace NutriTrack.Tests.Architecture;

/// <summary>
/// AC6 / NFR1: NutriTrack.Domain stays dependency-free. These guards run in dotnet test, so they
/// fail CI's build-and-test job and fail locally as well.
/// </summary>
public class DomainBoundaryTests
{
    private static readonly string[] ForbiddenItems = ["PackageReference", "ProjectReference", "FrameworkReference"];

    private static readonly Regex ForbiddenNamespace = new(
        @"\b(Microsoft\.Azure|Azure\.|Microsoft\.EntityFrameworkCore|Microsoft\.Extensions|Microsoft\.AspNetCore|System\.Net\.Http)\b",
        RegexOptions.CultureInvariant);

    [Theory]
    [InlineData(EmbeddedRepositoryFiles.DomainProject)]
    [InlineData(EmbeddedRepositoryFiles.DirectoryBuildProps)]
    public void Project_files_declare_no_package_project_or_framework_references(string logicalName)
    {
        var offending = ForbiddenItemsIn(EmbeddedRepositoryFiles.Read(logicalName));

        Assert.Empty(offending);
    }

    [Fact]
    public void Reference_detector_flags_each_forbidden_item()
    {
        const string project = """
            <Project Sdk="Microsoft.NET.Sdk" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
              <ItemGroup>
                <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
                <ProjectReference Include="..\Other\Other.csproj" />
                <FrameworkReference Include="Microsoft.AspNetCore.App" />
              </ItemGroup>
            </Project>
            """;

        Assert.Equal(ForbiddenItems, ForbiddenItemsIn(project));
    }

    [Fact]
    public void Domain_project_removes_the_System_Net_Http_implicit_using()
    {
        var removed = XDocument.Parse(EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.DomainProject))
            .Descendants()
            .Where(e => e.Name.LocalName == "Using")
            .Select(e => (string?)e.Attribute("Remove"));

        Assert.Contains("System.Net.Http", removed);
    }

    [Fact]
    public void Compiled_domain_references_only_the_base_class_library()
    {
        var references = typeof(Food).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty).ToList();

        var disallowed = references.Where(name => !IsAllowedReference(name)).ToList();

        Assert.NotEmpty(references);
        Assert.Empty(disallowed);
    }

    [Theory]
    [InlineData("System.Runtime", true)]
    [InlineData("netstandard", true)]
    [InlineData("mscorlib", true)]
    [InlineData("System.Net.Http", false)]
    [InlineData("Microsoft.Extensions.Logging", false)]
    [InlineData("Azure.Core", false)]
    public void Reference_allowlist_accepts_only_the_base_class_library(string name, bool allowed)
    {
        Assert.Equal(allowed, IsAllowedReference(name));
    }

    [Fact]
    public void Domain_sources_use_no_infrastructure_namespace()
    {
        var violations = EmbeddedRepositoryFiles.DomainSources()
            .SelectMany(file => file.Value.Split('\n').Select((line, i) => (file.Key, Line: i + 1, Text: line)))
            .Where(l => ForbiddenNamespace.IsMatch(l.Text))
            .Select(l => $"{l.Key}:{l.Line}: {l.Text.Trim()}")
            .ToList();

        Assert.Empty(violations);
    }

    [Fact]
    public void Source_scan_reaches_the_domain_types()
    {
        var files = EmbeddedRepositoryFiles.DomainSources().Keys.ToList();

        Assert.Contains("Food.cs", files);
        Assert.Contains("MealEntry.cs", files);
        Assert.Contains("DailyLog.cs", files);
        Assert.Contains("Common/MacroNutrients.cs", files);
        Assert.DoesNotContain(files, f => f.StartsWith("obj/", StringComparison.Ordinal) || f.StartsWith("bin/", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("using Microsoft.Extensions.Logging;", true)]
    [InlineData("using Microsoft.Azure.Cosmos;", true)]
    [InlineData("using Azure.Messaging.ServiceBus;", true)]
    [InlineData("var db = new Microsoft.EntityFrameworkCore.DbContext();", true)]
    [InlineData("using System.Net.Http;", true)]
    [InlineData("using System.Collections.ObjectModel;", false)]
    [InlineData("// Cosmos DB partition key /userId", false)]
    public void Namespace_matcher_flags_forbidden_namespaces_only(string line, bool expected)
    {
        Assert.Equal(expected, ForbiddenNamespace.IsMatch(line));
    }

    private static List<string> ForbiddenItemsIn(string projectXml) =>
        XDocument.Parse(projectXml)
            .Descendants()
            .Select(e => e.Name.LocalName)
            .Where(ForbiddenItems.Contains)
            .ToList();

    private static bool IsAllowedReference(string name) =>
        name is "netstandard" or "mscorlib"
        || (name.StartsWith("System.", StringComparison.Ordinal) && name != "System.Net.Http"
            && !name.StartsWith("System.Net.Http.", StringComparison.Ordinal))
        || name == "System";
}
