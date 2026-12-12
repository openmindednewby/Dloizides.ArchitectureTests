using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Dloizides.ArchitectureTests;

/// <summary>A third-party package key from dependency-allowlist.json and the layers allowed to use it.</summary>
public sealed record ThirdPartyScope(string Package, IReadOnlyCollection<ServiceLayer> Layers)
{
    /// <summary>Reads every nuget entry that has a scope from the allowlist JSON text.</summary>
    public static IReadOnlyList<ThirdPartyScope> FromAllowlist(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("nuget", out var nuget))
            return [];
        return nuget.EnumerateObject()
            .Where(entry => entry.Value.TryGetProperty("scope", out _))
            .Select(entry => new ThirdPartyScope(entry.Name, entry.Value.GetProperty("scope").EnumerateArray().Select(ParseLayer).ToArray()))
            .ToArray();
    }

    /// <summary>True when the type is in this package: a key ending in * matches by prefix, else by namespace.</summary>
    public bool Matches(string typeFullName) =>
        Package.EndsWith('*')
            ? typeFullName.StartsWith(Package.TrimEnd('*'), StringComparison.Ordinal)
            : typeFullName.StartsWith(Package + ".", StringComparison.Ordinal);

    private static ServiceLayer ParseLayer(JsonElement layer)
    {
        var name = layer.GetString() ?? string.Empty;
        return Enum.GetNames<ServiceLayer>().Contains(name, StringComparer.Ordinal)
            ? Enum.Parse<ServiceLayer>(name)
            : throw new FormatException($"Scope layer '{name}' is not one of {string.Join(", ", Enum.GetNames<ServiceLayer>())}.");
    }
}
