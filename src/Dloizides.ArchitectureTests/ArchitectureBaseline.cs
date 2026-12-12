using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Dloizides.ArchitectureTests;

/// <summary>A shrink-only file of known findings per rule: known ones pass, new ones fail, gone ones are stale.</summary>
public sealed class ArchitectureBaseline
{
    internal const string WriteEnabledVariable = "DLOIZIDES_ARCH_BASELINE_WRITE_ENABLED";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };
    private readonly IReadOnlyDictionary<string, string[]> _known;

    private ArchitectureBaseline(IReadOnlyDictionary<string, string[]> known) => _known = known;

    /// <summary>Reads the baseline file; a missing path or file is an empty baseline.</summary>
    public static ArchitectureBaseline Load(string? path) =>
        path is not null && File.Exists(path)
            ? new ArchitectureBaseline(JsonSerializer.Deserialize<Dictionary<string, string[]>>(File.ReadAllText(path)) ?? [])
            : new ArchitectureBaseline(new Dictionary<string, string[]>());

    /// <summary>Writes every rule's current findings, sorted, skipping rules with none.</summary>
    public static void Write(string path, IReadOnlyDictionary<string, IReadOnlyList<string>> findingsByRule)
    {
        var sorted = new SortedDictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var rule in findingsByRule.Where(pair => pair.Value.Count > 0))
            sorted[rule.Key] = rule.Value.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        File.WriteAllText(path, JsonSerializer.Serialize(sorted, Indented) + "\n");
    }

    /// <summary>Returns the findings of the rule the baseline does not list.</summary>
    public IReadOnlyList<string> Fresh(string rule, IEnumerable<string> findings)
    {
        var known = KnownFor(rule).ToHashSet(StringComparer.Ordinal);
        return findings.Where(finding => !known.Contains(finding)).ToArray();
    }

    /// <summary>Returns "rule: finding" for every baseline entry no longer found.</summary>
    public IReadOnlyList<string> Stale(IReadOnlyDictionary<string, IReadOnlyList<string>> findingsByRule) =>
        _known.Keys
            .Order(StringComparer.Ordinal)
            .SelectMany(rule => KnownFor(rule)
                .Except(findingsByRule.TryGetValue(rule, out var found) ? found : [], StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .Select(finding => $"{rule}: {finding}"))
            .ToArray();

    private string[] KnownFor(string rule) => _known.TryGetValue(rule, out var known) ? known : [];
}
