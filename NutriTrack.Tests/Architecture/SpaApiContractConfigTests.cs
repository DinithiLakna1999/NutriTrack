using System.Text.Json;
using System.Text.RegularExpressions;

namespace NutriTrack.Tests.Architecture;

/// <summary>
/// Story 63 guards on configuration that no runtime test exercises: the dev proxy target, the single
/// /v1 route group in the API, and the CI gate that must not be able to hide a failing test.
/// The proxy's shape (one /v1 context, no pathRewrite) is checked once, in NutriTrack.Web's
/// src/app/proxy-config.spec.ts.
/// </summary>
public class SpaApiContractConfigTests
{
    private static readonly Regex MapGroupCall = new(@"\bMapGroup\s*\(", RegexOptions.CultureInvariant);

    // Fails if either file moves the port without the other. It would still pass if both moved
    // together, which is intended: the rule is that they agree, not a fixed number.
    [Fact]
    public void ProxyConfig_Target_MatchesApiHttpLaunchProfile()
    {
        using var proxy = JsonDocument.Parse(EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.WebProxyConfig));
        using var launch = JsonDocument.Parse(EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.ApiLaunchSettings));

        Assert.True(proxy.RootElement.TryGetProperty("/v1", out var v1), "proxy.conf.json must have a /v1 context.");
        var target = v1.GetProperty("target").GetString();
        var applicationUrl = launch.RootElement.GetProperty("profiles").GetProperty("http").GetProperty("applicationUrl").GetString();

        Assert.False(string.IsNullOrWhiteSpace(applicationUrl), "The http launch profile must declare an applicationUrl.");
        Assert.Equal(applicationUrl, target);
    }

    // Fails on a second MapGroup call, even another "/v1" one, or if the group is removed. The
    // runtime check that every route starts with /v1/ lives in V1ContractTests and cannot tell one
    // group from two; this one covers the "single MapGroup" half of AC1.
    [Fact]
    public void ApiProgram_RouteGroups_DeclareSingleV1Group()
    {
        var program = StripLineComments(EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.ApiProgram));

        Assert.Single(MapGroupCall.Matches(program));
        Assert.Contains("MapGroup(\"/v1\")", program, StringComparison.Ordinal);
        Assert.Contains("v1.MapGet(\"/ping\"", program, StringComparison.Ordinal);
    }

    // The slice markers are asserted first, so an empty or truncated slice cannot pass the negative
    // checks vacuously; the positive anchors fail if the step is rewritten without the gate.
    // Comments are stripped, so a comment that names "|| true" as forbidden does not trip the check
    // and a comment saying "fail-fast: false" does not satisfy it.
    [Fact]
    public void CiWorkflow_BuildAndTestJob_CannotMaskTestFailures()
    {
        var workflow = EmbeddedRepositoryFiles.Read(EmbeddedRepositoryFiles.CiWorkflow).Replace("\r\n", "\n");
        var start = workflow.IndexOf("\n  build-and-test:\n", StringComparison.Ordinal);
        var end = workflow.IndexOf("\n  build-web:\n", StringComparison.Ordinal);

        Assert.True(start >= 0, "ci.yml must define the build-and-test job.");
        Assert.True(end > start, "ci.yml must define build-web after build-and-test.");
        var job = StripYamlComments(workflow[start..end]);

        string[] required =
        [
            "fail-fast: false",
            "shell: bash",
            "pipefail",
            "dotnet test NutriTrack.slnx",
            "--logger \"trx;",
            "--logger \"console;verbosity=normal\"",
            "|| status=$?",
            "exit \"$status\"",
            "if: always()",
        ];
        string[] forbidden = ["continue-on-error", "|| true", "--filter", "fail-fast: true"];

        var missing = required.Where(r => !job.Contains(r, StringComparison.Ordinal)).ToList();
        var present = forbidden.Where(f => job.Contains(f, StringComparison.Ordinal)).ToList();

        Assert.True(missing.Count == 0, "build-and-test is missing gate settings: " + string.Join(", ", missing));
        Assert.True(present.Count == 0, "build-and-test contains settings that can mask failures: " + string.Join(", ", present));
    }

    private static string StripYamlComments(string yaml) =>
        string.Join('\n', yaml.Split('\n').Where(line => !line.TrimStart().StartsWith('#')));

    private static string StripLineComments(string source) =>
        string.Join('\n', source.Replace("\r\n", "\n").Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));
}
