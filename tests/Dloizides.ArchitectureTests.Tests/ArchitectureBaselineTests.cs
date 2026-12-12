using System.Collections.Generic;
using System.IO;
using Xunit;

namespace Dloizides.ArchitectureTests.Tests;

public sealed class ArchitectureBaselineTests
{
    [Fact]
    public void Fresh_WithFindingInBaseline_ReportsOnlyTheNewOne()
    {
        var path = WriteTemp("""{ "Rule": ["known"] }""");

        var fresh = ArchitectureBaseline.Load(path).Fresh("Rule", ["known", "new"]);

        Assert.Equal(["new"], fresh);
    }

    [Fact]
    public void Fresh_WithoutBaselineFile_ReportsEveryFinding()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        var fresh = ArchitectureBaseline.Load(path).Fresh("Rule", ["a"]);

        Assert.Equal(["a"], fresh);
    }

    [Fact]
    public void Stale_WithBaselineEntryNoLongerFound_ReportsItWithItsRule()
    {
        var path = WriteTemp("""{ "Rule": ["kept", "gone"], "Removed": ["old"] }""");
        var findings = new Dictionary<string, IReadOnlyList<string>> { ["Rule"] = ["kept"] };

        var stale = ArchitectureBaseline.Load(path).Stale(findings);

        Assert.Equal(["Removed: old", "Rule: gone"], stale);
    }

    [Fact]
    public void Write_WithFindings_LoadsBackWithNothingFreshOrStale()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var findings = new Dictionary<string, IReadOnlyList<string>> { ["Rule"] = ["b", "a"], ["Empty"] = [] };

        ArchitectureBaseline.Write(path, findings);

        var baseline = ArchitectureBaseline.Load(path);
        Assert.Empty(baseline.Fresh("Rule", ["a", "b"]));
        Assert.Empty(baseline.Stale(findings));
        Assert.DoesNotContain("Empty", File.ReadAllText(path), System.StringComparison.Ordinal);
    }

    private static string WriteTemp(string json)
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        File.WriteAllText(path, json);
        return path;
    }
}
